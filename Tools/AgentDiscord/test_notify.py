"""Exercise the webhook sender against a local HTTP server, never Discord."""

import json
import io
import os
import sys
import tempfile
import threading
import types
import unittest
from contextlib import redirect_stdout
from email.parser import BytesParser
from email.policy import default
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from unittest.mock import patch

import notify


class Receiver(BaseHTTPRequestHandler):
    requests = []
    response_status = 200

    def do_POST(self):
        body = self.rfile.read(int(self.headers["Content-Length"]))
        self.requests.append((self.path, self.headers, body))
        self.send_response(self.response_status)
        if self.response_status == 307:
            self.send_header("Location", "/unexpected-redirect")
        self.send_header("Content-Type", "application/json")
        self.end_headers()
        self.wfile.write(b'{"id":"123"}')

    def log_message(self, *args):
        pass


class WebhookTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.server = ThreadingHTTPServer(("127.0.0.1", 0), Receiver)
        cls.thread = threading.Thread(target=cls.server.serve_forever, daemon=True)
        cls.thread.start()
        cls.url = f"http://127.0.0.1:{cls.server.server_port}/webhook?wait=true"

    @classmethod
    def tearDownClass(cls):
        cls.server.shutdown()
        cls.server.server_close()
        cls.thread.join()

    def setUp(self):
        Receiver.requests = []
        Receiver.response_status = 200

    def test_text_and_images_over_http(self):
        image_data = b"\x89PNG\r\n\x1a\nexample-image-bytes"
        with tempfile.TemporaryDirectory() as folder:
            image = Path(folder) / "my [screenshot].png"
            image.write_bytes(image_data)
            with patch.object(notify, "request_url", return_value=self.url):
                notify.send("unused", "@everyone Progress", [])
                notify.send("unused", "Screenshot ready", [image, image])

        self.assertEqual(len(Receiver.requests), 2)
        path, headers, body = Receiver.requests[0]
        self.assertEqual(path, "/webhook?wait=true")
        self.assertEqual(headers.get_content_type(), "application/json")
        self.assertEqual(headers["User-Agent"], notify.USER_AGENT)
        self.assertEqual(json.loads(body), {"content": "@everyone Progress", "allowed_mentions": {"parse": []}})

        _, headers, body = Receiver.requests[1]
        self.assertEqual(headers["User-Agent"], notify.USER_AGENT)
        message = BytesParser(policy=default).parsebytes(
            f"Content-Type: {headers['Content-Type']}\r\nMIME-Version: 1.0\r\n\r\n".encode() + body
        )
        parts = list(message.iter_parts())
        self.assertEqual([part.get_param("name", header="content-disposition") for part in parts],
                         ["payload_json", "files[0]", "files[1]"])
        self.assertEqual(json.loads(parts[0].get_payload(decode=True))["content"], "Screenshot ready")
        self.assertEqual([part.get_payload(decode=True) for part in parts[1:]], [image_data, image_data])
        self.assertTrue(all(part.get_content_type() == "image/png" for part in parts[1:]))
        self.assertEqual(len({part.get_filename() for part in parts[1:]}), 2)

    def test_json_escaped_newlines_render_as_spaced_paragraphs(self):
        text = r"**WattzUp**\n\n- First item\n- Second item\n\n**Pending:** Unity check"
        with patch.object(notify, "request_url", return_value=self.url):
            notify.send("unused", text, [])
        posted = json.loads(Receiver.requests[-1][2])["content"]
        self.assertEqual(posted, "**WattzUp**\n\n- First item\n- Second item\n\n**Pending:** Unity check")
        self.assertNotIn(r"\n", posted)

        # A real newline disables escaped-newline conversion for literal code examples.
        req = notify.make_request(self.url, "Actual line\n`literal \\n`", [])
        self.assertEqual(json.loads(req.data)["content"], "Actual line\n`literal \\n`")

    def test_targeted_user_mentions_are_opt_in(self):
        andrew, jeff = "123456789012345678", "234567890123456789"
        with patch.object(notify, "request_url", return_value=self.url):
            notify.send("unused", "**A017**\n- Needs review", [], [andrew, jeff, andrew])
            notify.send("unused", "@everyone <@123456789012345678> (silent)", [])
        posted = [json.loads(entry[2]) for entry in Receiver.requests]
        self.assertEqual(posted[0]["allowed_mentions"], {"parse": [], "users": [andrew, jeff]})
        self.assertIn(f"**Notify:** <@{andrew}> <@{jeff}>", posted[0]["content"])
        self.assertEqual(posted[1]["allowed_mentions"], {"parse": []})
        with patch.object(notify, "request_url", return_value=self.url):
            notify.send("unused", f"<@{andrew}> lihog lang ta da ah", [], [andrew])
        explicit = json.loads(Receiver.requests[-1][2])
        self.assertEqual(explicit["content"], f"<@{andrew}> lihog lang ta da ah")
        self.assertEqual(explicit["allowed_mentions"], {"parse": [], "users": [andrew]})
        for invalid in ("not-a-user", "123", "<@123456789012345678>", "0" * 21):
            with self.assertRaises(notify.NotifyError):
                notify.make_request(self.url, "Sample", [], [invalid])
        with self.assertRaises(notify.NotifyError):
            notify.make_request(self.url, "Sample", [], [str(10**16+i) for i in range(11)])

    def test_checked_in_team_member_names_and_usernames_ping_only_requested_ids(self):
        expected = {
            "Andrew": ("aranx", "757234395546648617"),
            "Jeff": ("Jep", "1401545367467589683"),
            "Kyle": ("Kyle", "890930690340823100"),
            "Wilbert": ("Zenvi", "659589037644054528"),
        }
        for name, (username, member_id) in expected.items():
            self.assertEqual(notify.resolve_member_ids([name, username.lower()]), [member_id, member_id])
        self.assertEqual(notify.resolve_member_ids([]), [])
        with self.assertRaisesRegex(notify.NotifyError, "Unknown WattzUp Discord member"):
            notify.resolve_member_ids(["not-a-member"])

        with patch.object(notify, "request_url", return_value=self.url):
            notify.send("unused", "**Review needed**\n\nPlease check the latest changes.", [],
                        notify.resolve_member_ids(["Kyle", "Jep", "kyle"]))
        payload = json.loads(Receiver.requests[-1][2])
        self.assertEqual(payload["allowed_mentions"], {
            "parse": [], "users": ["890930690340823100", "1401545367467589683"]
        })
        self.assertEqual(payload["content"].count("<@890930690340823100>"), 1)
        self.assertIn("\n\n", payload["content"])

    def test_cli_resolves_member_mentions_and_preserves_opt_in_numeric_ids(self):
        argv = ["notify.py", "--message", "**Finished**\n\nPushed.",
                "--mention-member", "kyle", "--mention-member", "aranx",
                "--mention-user", "234567890123456789"]
        with patch.object(sys, "argv", argv), \
             patch.object(notify, "configured_url", return_value="unused"), \
             patch.object(notify, "send") as mocked:
            self.assertEqual(notify.main(), 0)
        mocked.assert_called_once_with("unused", "**Finished**\n\nPushed.", [],
                                       ["234567890123456789", "890930690340823100", "757234395546648617"])

    def test_invalid_or_ambiguous_mapping_fails_closed(self):
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / "members.json"
            path.write_text('{"members":[{"name":"Kyle","username":"Kyle","id":"bad"}]}')
            with patch.object(notify, "MEMBERS_FILE", path):
                with self.assertRaisesRegex(notify.NotifyError, "mapping is missing or invalid"):
                    notify.resolve_member_ids(["Kyle"])
            path.write_text(json.dumps({"members": [
                {"name":"One","username":"shared","id":"111111111111111111"},
                {"name":"Two","username":"shared","id":"222222222222222222"}
            ]}))
            with patch.object(notify, "MEMBERS_FILE", path):
                with self.assertRaisesRegex(notify.NotifyError, "mapping is missing or invalid"):
                    notify.resolve_member_ids(["shared"])

    def test_confirmation_errors_and_redirects_do_not_retry(self):
        with patch.object(notify, "request_url", return_value=self.url):
            for status in (429, 307):
                Receiver.response_status = status
                with self.assertRaisesRegex(notify.NotifyError, f"HTTP {status}"):
                    notify.send("unused", "Progress", [])
        self.assertEqual(len(Receiver.requests), 2)

    def test_url_validation_and_input_limits(self):
        value = "https://discord.com/api/webhooks/123/secret-token?thread_id=456&wait=false"
        self.assertEqual(notify.request_url(value),
                         "https://discord.com/api/webhooks/123/secret-token?thread_id=456&wait=true")
        for bad in ("http://discord.com/api/webhooks/123/secret-token",
                    "https://discord.com.evil.test/api/webhooks/123/secret-token",
                    "https://discord.com/api/webhooks/123/secret-token#fragment"):
            with self.assertRaises(notify.NotifyError) as exc:
                notify.request_url(bad)
            self.assertNotIn("secret-token", str(exc.exception))
        with self.assertRaises(notify.NotifyError):
            notify.make_request(self.url, "", [])
        with self.assertRaises(notify.NotifyError):
            notify.make_request(self.url, "x" * 2001, [])
        with self.assertRaises(notify.NotifyError):
            notify.make_request(self.url, "Progress", ["image.png"] * 11)

    @unittest.skipIf(os.name == "nt", "Linux VPS environment.d fallback")
    def test_vps_environment_d_fallback_and_env_override(self):
        secret = "https://discord.com/api/webhooks/123/example-token"
        with tempfile.TemporaryDirectory() as directory:
            setting = Path(directory) / "90-wattzup-discord.conf"
            setting.write_text(f'# User-private setting\n{notify.SETTING}="{secret}"\n')
            setting.chmod(0o600)
            with patch.object(notify, "VPS_CONFIG", setting), patch.dict(os.environ, {}, clear=True):
                self.assertEqual(notify.configured_url(), secret)
                with patch.dict(os.environ, {notify.SETTING: "explicit-override"}):
                    self.assertEqual(notify.configured_url(), "explicit-override")
                with patch.dict(os.environ, {notify.SETTING: ""}):
                    self.assertEqual(notify.configured_url(), "")
                setting.chmod(0o644)
                self.assertEqual(notify.configured_url(), "")
                setting.chmod(0o600)
                setting.write_text(f'{notify.SETTING}="unterminated\n')
                self.assertEqual(notify.configured_url(), "")
                setting.unlink()
                self.assertEqual(notify.configured_url(), "")

    @unittest.skipUnless(os.name == "nt", "Windows user setup")
    def test_windows_private_setup_read_and_clear(self):
        settings = {}

        class Key:
            def __enter__(self):
                return self

            def __exit__(self, *args):
                pass

        def read(key, name):
            if name not in settings:
                raise FileNotFoundError(name)
            return settings[name], 1

        def remove(key, name):
            if name not in settings:
                raise FileNotFoundError(name)
            del settings[name]

        registry = types.SimpleNamespace(
            HKEY_CURRENT_USER=0, KEY_SET_VALUE=1, REG_SZ=1,
            OpenKey=lambda *args: Key(), CreateKeyEx=lambda *args: Key(),
            QueryValueEx=read, SetValueEx=lambda key, name, reserved, kind, value: settings.update({name: value}),
            DeleteValue=remove,
        )
        secret = "https://discord.com/api/webhooks/123/private-token"
        output = io.StringIO()
        with patch.dict(sys.modules, {"winreg": registry}), \
             patch.dict(os.environ, {notify.SETTING: "stale-inherited-value"}), \
             patch.object(sys.stdin, "isatty", return_value=True), \
             patch.object(notify.getpass, "getpass", return_value=secret), redirect_stdout(output):
            notify.configure()
            self.assertEqual(notify.configured_url(), secret)
            notify.clear()
            self.assertEqual(notify.configured_url(), "stale-inherited-value")
        self.assertNotIn(secret, output.getvalue())


if __name__ == "__main__":
    unittest.main()

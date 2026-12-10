import hashlib
import json
import tempfile
import unittest
from pathlib import Path

import analyze
import capture


class CaptureTests(unittest.TestCase):
    def test_isolated_apk_receipt_is_required(self):
        with tempfile.TemporaryDirectory() as directory:
            apk = Path(directory) / "fixture.apk"
            apk.write_bytes(b"expected payload")
            digest = hashlib.sha256(apk.read_bytes()).hexdigest()
            receipt = apk.with_name("veilward-android-build.json")
            fields = {"apkFileName": apk.name, "applicationId": capture.PACKAGE,
                      "developmentBuild": False, "apkSha256": digest}
            receipt.write_text(json.dumps(fields))
            self.assertEqual(capture.validate_apk(apk), digest)
            receipt.write_text(json.dumps(dict(fields, applicationId="com.veilward.spiritdefense")))
            with self.assertRaises(ValueError):
                capture.validate_apk(apk)
            receipt.write_text(json.dumps(fields))
            apk.write_bytes(b"different payload")
            with self.assertRaises(ValueError):
                capture.validate_apk(apk)

    def test_surface_latency_skips_invalid_fences(self):
        period, rows = capture.surface_latency("16666666\n1 0 2\n3 9223372036854775807 4\n5 6 7\n")
        self.assertEqual(period, 16666666)
        self.assertEqual(rows, [(5, 6, 7)])

    def test_surface_layer_names_on_android_14_and_16(self):
        layer = f"SurfaceView[{capture.PACKAGE}/com.unity3d.player.UnityPlayerGameActivity](BLAST)#483"
        requested_layer = f"1e52f1f {layer}"
        unrelated = requested_layer.replace(capture.PACKAGE, "com.veilward.spiritdefense")
        dump = f"{layer}\nRequestedLayerState{{{requested_layer} parentId=482}}\n"
        dump += f"RequestedLayerState{{{unrelated} parentId=479}}\n"
        self.assertEqual(capture.LAYER.findall(dump), [layer, requested_layer])

    def test_ordinary_relaunch_has_no_seed_extra(self):
        commands = []

        def adb(*command):
            commands.append(command)
            if "resolve-activity" in command:
                return capture.PACKAGE + "/.Activity"
            return "Status: ok"

        capture.launch(adb)
        self.assertEqual(commands[0], ("shell", "am", "force-stop", capture.PACKAGE))
        self.assertNotIn("--es", commands[-1])
        capture.launch(adb, "observatory")
        self.assertEqual(commands[-1][-6:], ("--es", "honor159", "observatory", "--ei", "honor159_seconds", "0"))

    def test_usb_screen_policy_is_restored_after_error(self):
        commands = []

        def adb(*command):
            commands.append(command)
            if command[-1] == "dumpsys battery":
                return "  USB powered: true\n"
            if "get" in command:
                return "1\n"
            return ""

        with self.assertRaisesRegex(RuntimeError, "capture failure"):
            with capture.keep_awake_on_usb(adb, 1500):
                raise RuntimeError("capture failure")
        self.assertIn(("shell", "svc", "power", "stayon", "usb"), commands)
        self.assertEqual(commands[-1], ("shell", "settings", "put", "global", "stay_on_while_plugged_in", "1"))

    def test_monotonic_log_time_is_parsed_on_honor(self):
        self.assertEqual(analyze.timestamp(" 19015.041 20781 20842 I Unity   : AND3_RUN cold-w8-x1-r1\n",
                                           "AND3_RUN"), 19015.041)


if __name__ == "__main__":
    unittest.main()

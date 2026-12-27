"""Smoke test for the installed APK on a disposable Android emulator."""
import re
import subprocess
import time
import xml.etree.ElementTree as ET

PACKAGE = "io.github.jos3bv.client.alpha"


def adb(*args):
    return subprocess.check_output(["adb", *args], text=True, timeout=35)


def await_node(key):
    for _ in range(10):
        time.sleep(1)
        adb("shell", "uiautomator", "dump", "/sdcard/ui.xml")
        page = ET.fromstring(adb("exec-out", "cat", "/sdcard/ui.xml"))
        for node in page.iter("node"):
            if node.get("resource-id") == PACKAGE + ":id/" + key:
                return node
    raise RuntimeError("Control unavailable: " + key)


def click(key):
    bounds = await_node(key).attrib["bounds"]
    x, y, right, bottom = map(int, re.findall(r"\d+", bounds))
    adb("shell", "input", "tap", str((x + right) // 2), str((y + bottom) // 2))


def check_screen(name):
    for _ in range(10):
        time.sleep(1)
        state = adb("shell", "dumpsys", "activity", "activities")
        if any("ResumedActivity" in line and PACKAGE in line and name in line for line in state.splitlines()):
            print("Visible", name)
            return
    raise RuntimeError("Activity unavailable: " + name)


adb("shell", "am", "start", "-W", "-n", PACKAGE + "/com.limelight.PcView")
check_screen("PcView")
click("settingsButton")
check_screen("StreamSettings")
adb("shell", "input", "keyevent", "BACK")
check_screen("PcView")
click("manuallyAddPc")
check_screen("AddComputerManually")
if PACKAGE in adb("logcat", "-d", "-b", "crash"):
    raise RuntimeError("Found an application crash")

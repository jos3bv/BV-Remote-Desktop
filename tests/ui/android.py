"""Smoke test for the installed APK on a disposable Android emulator."""
import re
import subprocess
import time
import xml.etree.ElementTree as ET

PACKAGE = "io.github.jos3bv.client.alpha2"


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


def pen_option():
    """Find and inspect the checkbox in its preference row, even on a short screen."""
    for _ in range(8):
        adb("shell", "uiautomator", "dump", "/sdcard/ui.xml")
        tree = ET.fromstring(adb("exec-out", "cat", "/sdcard/ui.xml"))
        nodes = list(tree.iter("node"))
        print("Titles", [n.get("text") for n in nodes if n.get("resource-id") == "android:id/title"])
        for title in nodes:
            if "S Pen" not in title.get("text", ""):
                continue
            # Framework preferences may put the checkbox and title in different
            # containers, and a ListView row need not be marked clickable.
            for row in reversed(nodes):
                if title not in row.iter("node"):
                    continue
                boxes = [n for n in row.iter("node") if n.get("checkable") == "true"]
                if len(boxes) == 1:
                    return boxes[0].get("checked") == "true", title.attrib["bounds"]
                if row.get("class") == "android.widget.ListView":
                    break
            print("Preference", ET.tostring(tree, encoding="unicode"))
        scroll = next((n for n in nodes if n.get("scrollable") == "true"), None)
        if scroll is None:
            print(ET.tostring(tree, encoding="unicode"))
            break
        left, top, right, bottom = map(int, re.findall(r"\d+", scroll.attrib["bounds"]))
        x = str((left + right) // 2)
        step = (bottom - top) // 4
        adb("shell", "input", "swipe", x, str(bottom - step), x, str(top + step), "700")
        time.sleep(0.6)
    raise RuntimeError("Missing S Pen preference")


adb("shell", "wm", "size", "1200x2000")
adb("shell", "wm", "density", "240")
adb("shell", "am", "start", "-W", "-n", PACKAGE + "/com.limelight.PcView")
check_screen("PcView")
click("settingsButton")
check_screen("StreamSettings")
for step, expected in enumerate([True, False, True]):
    checked, bounds = pen_option()
    if checked != expected:
        raise AssertionError("Unexpected pen setting")
    print("S Pen hover shortcut enabled:", checked)
    if step == 2:
        break
    left, top, right, bottom = map(int, re.findall(r"\d+", bounds))
    adb("shell", "input", "tap", str((left + right) // 2), str((top + bottom) // 2))
adb("shell", "input", "keyevent", "BACK")
check_screen("PcView")
click("manuallyAddPc")
check_screen("AddComputerManually")
if PACKAGE in adb("logcat", "-d", "-b", "crash"):
    raise RuntimeError("Found an application crash")

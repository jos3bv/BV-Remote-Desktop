"""Convert BV's simple filled SVG paths to Android VectorDrawable."""
import sys
from pathlib import Path
from xml.etree import ElementTree as ET

svg = ET.parse("client/display.svg").getroot()
vector = ET.Element("vector", {
    "xmlns:android": "http://schemas.android.com/apk/res/android",
    "android:width": "96dp", "android:height": "96dp",
    "android:viewportWidth": "96", "android:viewportHeight": "96",
})
for path in svg:
    ET.SubElement(vector, "path", {
        "android:fillColor": path.attrib["fill"],
        "android:pathData": path.attrib["d"],
        "android:fillType": "evenOdd" if path.get("fill-rule") else "nonZero",
    })
ET.ElementTree(vector).write(Path(sys.argv[1]), encoding="utf-8", xml_declaration=True)

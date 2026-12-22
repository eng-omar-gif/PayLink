#!/usr/bin/env python3
"""Fail CI when aggregate PayLink.Domain line coverage is not above 70%."""

from pathlib import Path
import sys
import xml.etree.ElementTree as ET


reports = list(Path("coverage").glob("**/coverage.cobertura.xml"))
if not reports:
    sys.exit("No Cobertura coverage reports were produced.")

lines = {}
for report in reports:
    root = ET.parse(report).getroot()
    for cls in root.findall(".//class"):
        filename = cls.attrib.get("filename", "").replace("\\", "/")
        if "/PayLink.Domain/" not in f"/{filename.strip('/')}" and "PayLink.Domain/" not in filename:
            continue
        for line in cls.findall("./lines/line"):
            key = (filename, line.attrib["number"])
            lines[key] = max(lines.get(key, 0), int(line.attrib.get("hits", "0")))

if not lines:
    sys.exit("Coverage reports contain no PayLink.Domain source lines.")

covered = sum(hits > 0 for hits in lines.values())
percentage = covered * 100 / len(lines)
print(f"PayLink.Domain line coverage: {covered}/{len(lines)} ({percentage:.2f}%)")
if percentage <= 70:
    sys.exit("PayLink.Domain line coverage must be greater than 70%.")

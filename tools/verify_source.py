#!/usr/bin/env python3
"""Dependency-free source structure verification; not a C# or Avalonia build."""
from pathlib import Path
import json
import re
import xml.etree.ElementTree as ET

root = Path(__file__).resolve().parents[1]
props = ET.parse(root / 'Directory.Build.props').getroot()
version = props.findtext('.//Version')
assert version and re.fullmatch(r'\d+\.\d+\.\d+', version), 'Invalid project version'
xmls = sorted(p for p in root.rglob('*') if p.suffix in {'.axaml', '.csproj', '.slnx', '.props'} and not {'bin', 'obj', 'artifacts'}.intersection(p.parts))
refs = 0
for p in xmls:
    tree = ET.parse(p)
    for node in tree.findall('.//ProjectReference'):
        refs += 1
        assert (p.parent / node.attrib['Include']).is_file(), f'Missing reference in {p}'
    if p.suffix == '.slnx':
        for node in tree.findall('.//Project'):
            assert (p.parent / node.attrib['Path']).is_file(), 'Missing solution project'
ui = root / 'src/AutoDiag.Desktop'
window = (ui / 'MainWindow.axaml').read_text(encoding='utf-8')
code = '\n'.join(p.read_text(encoding='utf-8') for p in ui.glob('*.cs'))
commands = sorted(set(re.findall(r'Command="\{Binding (\w+)', window)))
for cmd in commands:
    assert re.search(r'\bICommand\s+' + re.escape(cmd) + r'\s*\{', code), f'Missing command property {cmd}'
handlers = sorted(set(re.findall(r'\bClick="(\w+)"', window)))
for handler in handlers:
    assert re.search(r'\b' + re.escape(handler) + r'\s*\(', code), f'Missing handler {handler}'
pages = len(re.findall(r'<TabItem\s', window))
assert re.search(r'PageCount\s*=\s*'+str(pages)+r'\s*;', code), 'Page count mismatch'
for target in re.findall(r'CommandParameter="(\d+)"', window):
    assert int(target) < pages, f'Invalid navigation target {target}'
examples = sorted((root / 'examples').glob('*.json'))
for p in examples:
    json.loads(p.read_text(encoding='utf-8-sig'))
for name in ['prepare-hardware.ps1', 'package-windows.ps1']:
    assert 'Directory.Build.props' in (root / name).read_text(encoding='utf-8'), f'Version not read centrally: {name}'
assert 'version=AppVersion.Value' in (root/'src/AutoDiag.Cli/Program.cs').read_text(encoding='utf-8')
assert 'MIT License' in (root/'LICENSE').read_text(encoding='utf-8')
print(json.dumps(dict(version=version,xml_files=len(xmls),project_references=refs,pages=pages,command_properties=len(commands),click_handlers=len(handlers),json_examples=len(examples),result='static checks passed',limitation='not a C# build or UI runtime validation'),indent=2))

#!/usr/bin/env python3
"""Recreate temporary bilingual comic voice previews on a Mac with say, PyYAML and FFmpeg."""
import hashlib
import json
import subprocess
import tempfile
from pathlib import Path

import yaml

ROOT = Path(__file__).resolve().parents[2]
RESOURCE = ROOT / 'Assets/CloudMemoryLibrary/Resources/WorldMerge'
OUTPUT = RESOURCE / 'StoryVoice'
VOICES = {
    'iris': ('Tingting', 'Samantha'),
    'librarian': ('Flo (中文（中国大陆）)', 'Flo (英语（美国）)'),
    'foreman': ('Tingting', 'Samantha'),
    'other': ('Eddy (中文（中国大陆）)', 'Daniel'),
}


def role(speaker):
    if speaker.startswith('IRIS') or speaker == '裂隙化身':
        return 'iris'
    if '馆员' in speaker:
        return 'librarian'
    if '领队' in speaker:
        return 'foreman'
    return 'other'


def panels():
    asset = ROOT / 'Assets/Art/ThreeBoss/Campaign.asset'
    campaign = yaml.safe_load('\n'.join(asset.read_text().splitlines()[3:]))['MonoBehaviour']
    result = [panel for key in ('prologueComic', 'archiveComic', 'manualComic', 'endingComic') for panel in campaign[key]]
    for chapter in campaign['chapters']:
        for key in ('introductionComic', 'aftermathComic', 'relayComic'):
            result.extend(chapter[key])
    return result


def main():
    translations = {line['zh']: line['en'] for line in json.loads((RESOURCE / 'story-translation.json').read_text())['lines']}
    OUTPUT.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory(prefix='sixth-chime-voice-') as temp:
        aiff = Path(temp) / 'voice.aiff'
        for panel in panels():
            caption = panel['caption']
            speaker = panel['speaker'] or ''
            part = role(speaker)
            key = hashlib.sha256((speaker + '\n' + caption).encode()).hexdigest()[:16]
            for i, language in enumerate(('zh', 'en')):
                line = caption if i == 0 else translations.get(caption)
                if not line:
                    continue
                wav = OUTPUT / f'{key}_{language}.wav'
                if wav.exists():
                    continue
                subprocess.run(['say', '-v', VOICES[part][i], '-r', '180' if i == 0 else '155', '-o', str(aiff), line], check=True)
                filters = 'highpass=f=80,lowpass=f=7000,alimiter=limit=.78'
                if part == 'iris':
                    filters = 'highpass=f=125,lowpass=f=4300,aecho=0.85:0.78:12:0.14,alimiter=limit=.78'
                subprocess.run(['ffmpeg', '-hide_banner', '-loglevel', 'error', '-y', '-i', str(aiff), '-af', filters,
                                '-ac', '1', '-ar', '44100', '-c:a', 'pcm_s16le', str(wav)], check=True)
                aiff.unlink()
                print(wav.name)


if __name__ == '__main__':
    main()

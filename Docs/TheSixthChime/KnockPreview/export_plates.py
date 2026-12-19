from pathlib import Path
from playwright.sync_api import sync_playwright
import argparse,base64,wave
parser=argparse.ArgumentParser()
parser.add_argument("--only",nargs="+")
parser.add_argument("--channel",default="msedge")
args=parser.parse_args()
here=Path(__file__).resolve().parent
dest=here.parents[2]/'Assets/CloudMemoryLibrary/Resources/WorldMerge/InkStory'
dest.mkdir(exist_ok=True)
with sync_playwright() as pw:
    browser=pw.chromium.launch(channel=args.channel,headless=True,args=['--disable-gpu'])
    page=browser.new_page()
    page.set_content((here/'preview.html').read_text(encoding='utf8').split('let photo=')[0].replace('484,81+hit*21','484,81+hit*11').replace('-.24+hit*.24','.18-hit*.18')+'\n'+(here/'scenes.js').read_text(encoding='utf8')+(here/'plates.js').read_text(encoding='utf8')+'</script>')
    wide='hall home tower quake lich warden knight keeper saved lever pull open reports chief dark seal shelf repeatedRecord burnedManual anchorWell gateRelay coreDais coreDanger lastStroke ledgerSigned dawnDesk'.split()
    for name in 'face blink door scratch note tap pen clock dawn anchors bridge signal one two quill manual'.split()+wide:
        w,h={'face':(480,490),'blink':(480,490),'door':(690,490),'scratch':(690,490),'note':(680,490),'tap':(700,291),'pen':(700,291)}.get(name,(600,600))
        if name in wide:w,h=706,466
        if name=="manual" or (args.only and name not in args.only):continue
        data=page.evaluate('a=>plate(...a)',[name,w,h])
        (dest/(name+'.png')).write_bytes(base64.b64decode(data))
    browser.close()
if args.only and 'two_knocks' not in args.only:raise SystemExit(0)
with wave.open(str(here/'sound.wav'),'rb') as src:
    rate=src.getframerate()
    src.setpos(int(rate*9.93))
    with wave.open(str(dest/'two_knocks.wav'),'wb') as f:
        f.setparams(src.getparams())
        f.writeframes(src.readframes(int(rate*3.45)))

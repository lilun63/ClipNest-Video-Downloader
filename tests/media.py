"""Offline integration: create synthetic H.264/AAC DASH, serve only that directory on loopback."""
import http.server
import json
import subprocess
import threading
import tempfile
from pathlib import Path
from functools import partial

root = Path(__file__).resolve().parents[1]
tools = root / 'dist' / 'ClipNest-1.2.0' / 'tools'

def packets(path, stream):
    cmd = [tools/'ffprobe.exe', '-v','error','-select_streams',stream,
           '-show_packets','-show_entries','packet=data_hash','-show_data_hash','sha256',
           '-of','json',path]
    return [p['data_hash'] for p in json.loads(subprocess.check_output(cmd))['packets']]
with tempfile.TemporaryDirectory(dir=root / 'build') as tmp:
    base = Path(tmp)
    src = base / 'source'
    src.mkdir()
    dest = base / '結果 & clips'
    subprocess.run([tools / 'ffmpeg.exe', '-loglevel', 'error', '-f', 'lavfi',
                    '-i', 'testsrc2=size=640x360:rate=24', '-f', 'lavfi',
                    '-i', 'anoisesrc=color=pink:amplitude=0.01:sample_rate=44100:seed=82', '-t', '3', '-map', '0:v', '-map', '1:a',
                    '-c:v', 'libx264', '-preset', 'ultrafast', '-c:a', 'aac', '-f', 'dash',
                    '-adaptation_sets', 'id=0,streams=v id=1,streams=a', 'fixture.mpd'], cwd=src, check=True)
    for i in [0,1]:
        (base/f'stream{i}.mp4').write_bytes((src/f'init-stream{i}.m4s').read_bytes()+
            b''.join(f.read_bytes() for f in sorted(src.glob(f'chunk-stream{i}-*.m4s'))))
    subs = ''
    for idx,lang in enumerate(('zh-Hant','en','zh-Hans')):
        (src/(lang+'.vtt')).write_text('WEBVTT\n\n00:00:00.250 --> 00:00:02.000\nClipNest 測試 '+lang+'\n\n', encoding='utf8')
        subs += f'<AdaptationSet id="{idx+2}" contentType="text" mimeType="text/vtt" lang="{lang}"><Representation id="sub{idx}" bandwidth="128"><BaseURL>{lang}.vtt</BaseURL></Representation></AdaptationSet>\n'
    manifest = (src/'fixture.mpd').read_text(encoding='utf8')
    (src/'captions.mpd').write_text(manifest.replace('</Period>',subs+'</Period>'),encoding='utf8')
    handler = partial(http.server.SimpleHTTPRequestHandler, directory=str(src))
    with http.server.ThreadingHTTPServer(('127.0.0.1', 0), handler) as server:
        thread = threading.Thread(target=server.serve_forever, daemon=True)
        thread.start()
        try:
            subprocess.run([root / 'build' / 'Checks.exe', dest,
                            f'http://127.0.0.1:{server.server_port}/fixture.mpd'],check=True,timeout=180)
        finally:
            server.shutdown()
            thread.join()
    for ext in ['mp4', 'mkv', 'mp3','m4a']:
        files = [f for f in dest.glob('*.'+ext) if not f.name.startswith('existing')]
        assert len(files) == 1, files
        streams = json.loads(subprocess.check_output([tools/'ffprobe.exe', '-v','error',
            '-show_entries','stream=codec_type,codec_name,width,height,bit_rate:format=duration','-of','json',files[0]]))
        kinds = ['audio','video'] if ext in ('mp4','mkv') else ['audio']
        assert sorted(s['codec_type'] for s in streams['streams']) == kinds, streams
        if ext == 'mp3':
            assert streams['streams'][0]['codec_name']=='mp3' and int(streams['streams'][0]['bit_rate'])==192000
        else:
            for selector,idx in [('v',0),('a',1)]:
                if selector=='v' and 'video' not in kinds: continue
                original = packets(base/f'stream{idx}.mp4',selector)
                saved = packets(files[0],selector)
                assert original and original==saved,(ext, selector, len(original),len(saved))
                print('PASS identical encoded packets', ext, selector, len(saved))
        assert abs(float(streams['format']['duration'])-3)<0.2, streams
        print('PASS FFprobe', ext, streams)

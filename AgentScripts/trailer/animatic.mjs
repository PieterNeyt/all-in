// A rough film of the staging, two pictures a second, in place of the shots of Unity: animatic.mjs <ffmpeg> <folder> <width>x<height>
import fs from 'fs';
import { spawnSync } from 'child_process';
import { draw } from './stage.mjs';
import { shots } from './plan.mjs';

const [ffmpeg, folder, size] = process.argv.slice(2), [w, h] = size.split('x').map(Number), Each = 30;
fs.mkdirSync(folder, { recursive: true });
for (const s of shots.filter(s => s.set !== 'Card')) {
    const file = `${folder}/${s.name}.mp4`, frames = Math.round((s.end - s.start) * 60);
    if (fs.existsSync(file)) continue;
    // The opening film has its own staging, so here it is only a dark blue hole.
    let input = ['-f', 'lavfi', '-i', `color=0x141c30:s=${size}:r=60`];
    if (s.set !== 'Arrival') {
        for (let i = 0; i * Each < frames; i++) draw(s, i * Each / frames, w, h).save(`${folder}/part ${String(i).padStart(3, '0')}.png`);
        input = ['-framerate', String(60 / Each), '-i', `${folder}/part %03d.png`];
    }
    const made = spawnSync(ffmpeg, ['-y', '-loglevel', 'error', ...input, '-vf', 'fps=60,tpad=stop_mode=clone:stop_duration=2,format=yuv420p,setparams=color_primaries=bt709:color_trc=bt709:colorspace=bt709:range=tv', '-frames:v', String(frames), '-r', '60', '-video_track_timescale', '60000', '-c:v', 'libx264', '-preset', 'veryfast', '-crf', '16', '-threads', '2', file], { stdio: 'inherit' });
    if (made.status !== 0) throw new Error(`ffmpeg stopped at ${s.name}`);
    for (const f of fs.readdirSync(folder)) if (f.startsWith('part ')) fs.unlinkSync(`${folder}/${f}`);
}

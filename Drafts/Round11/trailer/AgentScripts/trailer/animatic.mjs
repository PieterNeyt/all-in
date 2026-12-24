// The shots of the trailer drawn outside Unity, in place of those of TrailerFilm, with the same names and the same .json of where everybody is. Ten pictures a second, small, made larger.
// animatic.mjs <ffmpeg> <folder> <width>x<height> [name ...]
import fs from 'fs';
import { spawn } from 'child_process';
import { once } from 'events';
import { Stage } from './stage.mjs';
import { shots } from './plan.mjs';

const [ffmpeg, folder, size, ...only] = process.argv.slice(2), Each = 6, w = 960, h = 540;
fs.mkdirSync(folder, { recursive: true });
for (const s of shots.filter(s => s.set !== 'Card' && (!only.length || only.some(n => s.name.startsWith(n))))) {
    const frames = Math.round(s.end * 60) - Math.round(s.start * 60), stage = new Stage(s), moments = [];
    const film = spawn(ffmpeg, ['-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', `${w}x${h}`, '-r', String(60 / Each), '-i', '-', '-vf', `scale=${size.replace('x', ':')}:flags=bicubic:out_color_matrix=bt709:out_range=tv,fps=60,format=yuv420p,setparams=color_primaries=bt709:color_trc=bt709:colorspace=bt709:range=tv`,
        '-frames:v', String(frames), '-r', '60', '-video_track_timescale', '60000', '-c:v', 'libx264', '-preset', 'veryfast', '-crf', '14', '-bf', '0', '-threads', '4', `${folder}/${s.name}.mp4`], { stdio: ['pipe', 'inherit', 'inherit'] });
    const done = once(film, 'exit');
    for (let f = 0; f < frames; f += Each) {
        const p = stage.draw(f / 60, w, h);
        if (!film.stdin.write(Buffer.from(p.c))) await once(film.stdin, 'drain');
        moments.push({ frame: f, boxes: stage.boxes(p) });
    }
    film.stdin.end();
    if ((await done)[0] !== 0) throw new Error(`ffmpeg stopped at ${s.name}`);
    fs.writeFileSync(`${folder}/${s.name}.json`, JSON.stringify({ moments }));
    console.log(`${s.name}: ${frames} frames`);
}

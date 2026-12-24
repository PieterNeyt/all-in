// Fetches the orchestra recordings (CC0) again and cuts them to what the trailer needs: node recordings.mjs <ffmpeg>. Only needed when a recording is added; the result lies in recordings/.
import fs from 'fs';
import os from 'os';
import path from 'path';
import { execFileSync, spawnSync } from 'child_process';
import { fileURLToPath } from 'url';

const from = 'https://raw.githubusercontent.com/sgossner/VSCO-2-CE/master/', here = path.dirname(fileURLToPath(import.meta.url));
// [name, file in the library, seconds that are kept]
const wanted = [
    ['Piano G2', 'Keys/Upright Nr1/UR1_G2_mf_RR1.wav', 5], ['Piano G4', 'Keys/Upright Nr1/UR1_G4_mf_RR1.wav', 4], ['Piano C5', 'Keys/Upright Nr1/UR1_C5_mf_RR1.wav', 4], ['Piano low', 'Keys/Upright Nr1/UR1_C1_f_RR1.wav', 7],
    ['Glockenspiel G', 'Percussion/Glock/glock_medium_G5.wav', 3],
    ['Bass bowed', 'Strings/Solo Contrabass/SusNV/BKCtbss_SusNV_D1_v3_rr1.wav', 9], ['Bass short 1', 'Strings/Solo Contrabass/Spic/BKCtbss_Spic_D1_v3_rr1.wav', 1], ['Bass short 2', 'Strings/Solo Contrabass/Spic/BKCtbss_Spic_D1_v3_rr2.wav', 1], ['Bass plucked', 'Strings/Solo Contrabass/Pizz/BKCtbss_Pizz_E0_v3_rr1.wav', 2.5],
    ['Cello short 1', 'Strings/Cello Section/spic/spic_D2_v2_RR1.wav', 1.2], ['Cello short 2', 'Strings/Cello Section/spic/spic_D2_v2_RR2.wav', 1.2], ['Cello trembles', 'Strings/Cello Section/trem/trem_D2_v2_1.wav', 5],
    ['Cello plucked D', 'Strings/Cello Section/pizzT/pizzT_D2_v2_RR1.wav', 1.5], ['Cello plucked A', 'Strings/Cello Section/pizzT/pizzT_A2_v2_RR1.wav', 1.5], ['Cello plucked E', 'Strings/Cello Section/pizzT/pizzT_E3_v2_RR1.wav', 1.2],
    ['Violins tremble', 'Strings/Violin Section/Trem/VlnEns_Trem_B4_v2.wav', 6],
    ['Tuba', 'Brass/Tuba/sus/Tuba3_sus_D2_v3_rr1_Mid.wav', 4], ['Tuba low', 'Brass/Tuba/sus/Tuba3_sus_D#1_v3_rr1_Mid.wav', 3], ['Trombone', 'Brass/Tenor Trombone/sus/tenortbn_sus_D2_v3_1.wav', 5], ['Trombone low', 'Brass/Tenor Trombone/sus/tenortbn_sus_D#1_v3_1.wav', 4],
    ['Drum huge', 'VSCO 1 Percussion/drums/bass/bdrum3_fff_1.wav', 4], ['Drum short', 'VSCO 1 Percussion/drums/bass/bdrum_muted_fff_1.wav', 1.5], ['Drum soft', 'VSCO 1 Percussion/drums/bass/bdrum_muted_mp_1.wav', 1], ['Drum skin 1', 'VSCO 1 Percussion/drums/other/ethnic/giant/mallet/EthnicLargeMallet_hit_ff_1.wav', 1.2], ['Drum skin 2', 'VSCO 1 Percussion/drums/other/ethnic/giant/mallet/EthnicLargeMallet_hit_ff_2.wav', 1.2], ['Drum rubbed', 'Percussion/bassdrum_rub2_v1.wav', 3], ['Drum rubbed long', 'Percussion/bassdrum_rub3_v1.wav', 7],
    ['Gong', 'Percussion/gongHit_f.wav', 10], ['Gong hard', 'Percussion/gongHit_fff.wav', 6], ['Cymbal grows', 'Percussion/susCymb1-cresc-Median_v1.wav', 5], ['Cymbal bowed', 'Percussion/susCymb1-bow-2.wav', 2.6], ['Iron struck', 'Percussion/BrakeDrum1_Hammer_v3_Sum.wav', 1.5], ['Chain ground', 'Miscellania Raw/Misc 1/chain_grind.wav', 1],
];
const temp = fs.mkdtempSync(path.join(os.tmpdir(), 'recordings-'));
for (const [name, file, seconds] of wanted) {
    const answer = await fetch(from + file.split('/').map(encodeURIComponent).join('/'));
    if (!answer.ok) throw new Error(`${answer.status} for ${file}`);
    const raw = path.join(temp, 'raw.wav');
    fs.writeFileSync(raw, Buffer.from(await answer.arrayBuffer()));
    // One channel, as loud as 16 bits can hold: the room around it is made in the mix.
    const cut = ['-hide_banner', '-y', '-i', raw, '-t', String(seconds), '-af'], one = `pan=mono|c0=0.5*c0+0.5*c1,highpass=f=22,afade=t=out:st=${seconds * 0.85}:d=${seconds * 0.15}`;
    const peak = +/max_volume: (\S+) dB/.exec(spawnSync(process.argv[2], [...cut, one + ',volumedetect', '-f', 'null', '-']).stderr)[1];
    execFileSync(process.argv[2], [...cut, `${one},volume=${-1 - peak}dB`, '-ar', '48000', '-c:a', 'pcm_s16le', path.join(here, 'recordings', name + '.wav')], { stdio: 'ignore' });
}
fs.rmSync(temp, { recursive: true });
console.log(`${wanted.length} recordings`);

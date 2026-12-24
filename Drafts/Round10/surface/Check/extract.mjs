// Takes one pass out of a ShaderLab file as plain HLSL: node extract.mjs <shader> <pass> <out>
import fs from 'fs';
import path from 'path';
const [,, from, pass, to] = process.argv;
const text = fs.readFileSync(from, 'utf8').replace(/\r/g, '');
const shared = text.match(/HLSLINCLUDE\n([\s\S]*?)ENDHLSL/)[1];
const own = text.split(/\n\s*Pass\n/).find(p => p.includes(`Name "${pass}"`)).match(/HLSLPROGRAM\n([\s\S]*?)ENDHLSL/)[1];
// Files beside the shader are given with their whole path. Lines that start with #pragma mean nothing to the compiler.
const here = (process.env.SHADERS || path.dirname(path.resolve(from))).replace(/\\/g, '/');
const whole = s => s.replace(/#include "(?!Packages)([^"]+)"/g, (_, f) => `#include "${fs.existsSync(path.join(path.dirname(path.resolve(from)), f)) ? path.dirname(path.resolve(from)).replace(/\\/g, '/') : here}/${f}"`);
fs.writeFileSync(to, whole(shared + own).replace(/^\s*#pragma (?!once).*$/gm, ''));

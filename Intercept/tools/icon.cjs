// Run with Node and sharp. The game has no runtime image dependency.
const sharp = require('sharp');
const fs = require('node:fs');
const path = require('node:path');
const demo = path.join(__dirname, '../../InterceptDemo');
async function build() {
  const sizes=[16,20,24,32,40,48,64,96,128,256];
  const frames = await Promise.all(sizes.map(n=>sharp(path.join(demo,'Intercept.svg'), { density: 288 })
    .resize(n,n).png().toBuffer()));
  const table=Buffer.alloc(6+16*sizes.length);
  table.writeUInt16LE(1,2);
  table.writeUInt16LE(sizes.length,4);
  let offset=table.length;
  frames.forEach((frame,i)=>{
    const at=6+16*i;
    table[at]=table[at+1]=sizes[i]%256;
    table.writeUInt16LE(1,at+4);
    table.writeUInt16LE(32,at+6);
    table.writeUInt32LE(frame.length,at+8);
    table.writeUInt32LE(offset,at+12);
    offset+=frame.length;
  });
  fs.writeFileSync(path.join(demo,'Intercept.ico'), Buffer.concat([table,...frames]));
  if (process.argv[2]) fs.writeFileSync(process.argv[2], frames.at(-1));
}
build().catch(e=>{ console.error(e); process.exitCode=1; });

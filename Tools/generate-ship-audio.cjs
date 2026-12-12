// Original synthesized prototype audio; no external samples.
const fs = require('node:fs');
const out = 'Assets/Resources/ShipAudio'; fs.mkdirSync(out, {recursive:true});
const rate=22050, tau=Math.PI*2;
function wav(name, seconds, synth) {
 const count=Math.round(seconds*rate), data=Buffer.alloc(count*4+44);
 data.write('RIFF');data.writeUInt32LE(data.length-8,4);data.write('WAVEfmt ',8);data.writeUInt32LE(16,16);data.writeUInt16LE(1,20);data.writeUInt16LE(2,22);data.writeUInt32LE(rate,24);data.writeUInt32LE(rate*4,28);data.writeUInt16LE(4,32);data.writeUInt16LE(16,34);data.write('data',36);data.writeUInt32LE(count*4,40);
 let peak=0;
 for(let i=0;i<count;i++)for(let c=0;c<2;c++){let v=synth(i/rate,c,seconds);peak=Math.max(peak,Math.abs(v));data.writeInt16LE(Math.round(Math.max(-1,Math.min(1,v))*32767),44+i*4+c*2);}
 fs.writeFileSync(`${out}/${name}.wav`,data); console.log(name,seconds+'s','peak='+peak.toFixed(3));
}
const hz=n=>440*2**((n-69)/12);
// Eight bars at 80 BPM. Pads return to the same chord across the loop boundary.
const chords=[[48,55,58,63],[44,51,56,60],[51,55,58,62],[46,53,58,62]];
wav('LoungeMusic',24,(t,c)=>{
 let sum=0;
 for(let k=-1;k<=4;k++){
  let age=t-k*6, chord=chords[(k+4)%4];
  if(age<0||age>=7.5)continue;
  let env=Math.min(1,age/1.5)*Math.min(1,(7.5-age)/1.5);
  for(let j=0;j<4;j++){let f=hz(chord[j]);sum+=.027*env*(Math.sin(tau*f*t+c*.12*j)+.15*Math.sin(tau*f*2*t));}
 }
 // Sparse soft bell accents, fading completely before the loop boundary.
 const notes=[72,79,75,70,68,75,72,67,75,82,79,74,70,77,74,69];
 let beat=Math.floor(t/1.5), age=t-beat*1.5, f=hz(notes[beat%notes.length]);
 sum+=.045*Math.min(1,age/.025)*Math.exp(-age*4)*(Math.sin(tau*f*age)+.2*Math.sin(tau*f*2*age));
 return sum*2.4*Math.min(1,t/.35,(24-t)/.35);
});
// Periodic low-frequency air bed: every component completes an integer number of cycles.
wav('CabinAir',12,(t,c)=>{
 let value=.07*Math.sin(tau*48*t)+.025*Math.sin(tau*72*t);
 for(let k=0;k<36;k++){let f=(1400+k*127)/12;value+=.007*Math.sin(tau*f*t+k*k*1.618+c*.7);}
 return value*(.85+.15*Math.cos(tau*t/12));
});
function cue(name,notes,length=.55){wav(name,length,(t,c)=>{let sum=0;notes.forEach((f,i)=>{let a=t-i*.09;if(a>=0)sum+=.14*Math.min(1,a/.008)*Math.exp(-a*11)*Math.sin(tau*f*a);});return sum*Math.min(1,(length-t)/.04);});}
cue('TerminalReady',[440,660]);cue('MessageSent',[520,780],.45);cue('VoteLocked',[330,440],.5);cue('Reveal',[392,494,587],.85);
wav('PowerDown',.8,(t,c,d)=>.16*Math.sin(tau*(180*t-90*t*t))*Math.sin(Math.PI*t/d));
wav('PowerUp',.8,(t,c,d)=>.12*Math.sin(tau*(80*t+130*t*t))*Math.sin(Math.PI*t/d));

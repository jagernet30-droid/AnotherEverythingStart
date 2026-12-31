// Synthesizes a punchy 55-second 48kHz stereo Apple-keynote minimalist beat + typing clicks & whooshes
import fs from "fs";

const sampleRate = 48000;
const durationSec = 55;
const numSamples = sampleRate * durationSec;
const left = new Float32Array(numSamples);
const right = new Float32Array(numSamples);

const bpm = 124;
const beatSec = 60 / bpm;

// Clean modern chord progression (C minor 9 -> Ab maj7 -> Eb maj7 -> Bb add9)
const chords = [
  [130.81, 155.56, 196.0, 233.08, 293.66],
  [103.83, 155.56, 196.0, 246.94, 311.13],
  [155.56, 196.0, 233.08, 293.66, 349.23],
  [116.54, 174.61, 233.08, 261.63, 349.23],
];

// Deterministic pseudo-random for crisp hi-hats
let seed = 1337;
function rand() {
  seed = (seed * 16807) % 2147483647;
  return (seed - 1) / 2147483646;
}

for (let i = 0; i < numSamples; i++) {
  const t = i / sampleRate;
  const barLen = beatSec * 4;
  const chordIdx = Math.floor(t / barLen) % 4;
  const chord = chords[chordIdx];

  // Master envelope
  let env = 1.0;
  if (t < 0.7) env = t / 0.7;
  else if (t > durationSec - 1.8) env = Math.max(0, (durationSec - t) / 1.8);

  // Beat kicks in cleanly at Scene 3 Reveal (11.5s) and eases out at Outro (50.5s)
  const grooveActive = t >= 11.5 && t < 50.5;
  const beatPos = (t % beatSec) / beatSec;
  const halfBeatPos = (t % (beatSec * 0.5)) / (beatSec * 0.5);

  // Warm airy pad (quieter during intro tension, fuller after reveal)
  const padGain = grooveActive ? 0.052 : 0.036;
  const sidechain = grooveActive ? 0.62 + 0.38 * Math.pow(beatPos, 0.4) : 1.0;
  let padL = 0;
  let padR = 0;
  for (let n = 0; n < chord.length; n++) {
    const f = chord[n];
    padL += Math.sin(2 * Math.PI * f * t + n * 0.5) * (padGain / (1 + n * 0.28));
    padR += Math.sin(2 * Math.PI * (f * 1.003) * t + n * 0.8) * (padGain / (1 + n * 0.28));
  }

  let kick = 0;
  let hat = 0;
  let pluck = 0;

  if (grooveActive) {
    // Punchy minimalist Apple-style soft kick on every beat
    const kt = t % beatSec;
    if (kt < 0.18) {
      const kFreq = 46 + 95 * Math.exp(-kt * 32);
      kick = Math.sin(2 * Math.PI * kFreq * kt) * Math.exp(-kt * 16) * 0.30;
    }

    // Crisp minimalist hi-hat tick on off-beats
    const ht = (t + beatSec * 0.5) % beatSec;
    if (ht < 0.032) {
      hat = (rand() * 2 - 1) * Math.exp(-ht * 130) * 0.055;
    }

    // Subtle rhythmic synth arpeggio pluck on 8th notes
    const pt = t % (beatSec * 0.5);
    const step = Math.floor(t / (beatSec * 0.5)) % chord.length;
    const pf = chord[step] * 2;
    if (pt < 0.16) {
      pluck = Math.sin(2 * Math.PI * pf * pt) * Math.exp(-pt * 22) * 0.048;
    }
  } else if (t < 11.5) {
    // Subtle tension pulse during intro roast
    const barT = t % 2.0;
    if (barT < 0.35) {
      kick = Math.sin(2 * Math.PI * 55 * barT) * Math.exp(-barT * 9) * 0.14;
    }
  }

  left[i] = (padL * sidechain + kick + hat * 0.8 + pluck * 1.1) * env;
  right[i] = (padR * sidechain + kick + hat * 1.1 + pluck * 0.85) * env;
}

// Smooth transition whooshes on major scene cuts
function addWhoosh(centerSec, amp = 0.085) {
  const start = Math.max(0, Math.floor((centerSec - 0.28) * sampleRate));
  const end = Math.min(numSamples, Math.floor((centerSec + 0.28) * sampleRate));
  for (let i = start; i < end; i++) {
    const p = (i - start) / (end - start);
    const wEnv = Math.sin(p * Math.PI);
    const freq = 170 + p * 760;
    const s = Math.sin(2 * Math.PI * freq * (i / sampleRate)) * wEnv * wEnv * amp;
    left[i] += s;
    right[i] += s;
  }
}
[5.0, 11.5, 17.0, 25.5, 37.5, 43.5, 49.5].forEach((s) => addWhoosh(s));

// Crisp subtle typing clicks during Side-by-Side (17.75s) and Rapid 6-Query Showcase (25.5s..37.5s)
function addClick(sec) {
  const start = Math.floor(sec * sampleRate);
  const len = Math.floor(0.016 * sampleRate);
  for (let k = 0; k < len && start + k < numSamples; k++) {
    const e = Math.exp(-k / (sampleRate * 0.003));
    const s = (Math.sin(2 * Math.PI * 2100 * (k / sampleRate)) * 0.45 + (rand() - 0.5) * 0.4) * e * 0.085;
    left[start + k] += s;
    right[start + k] += s;
  }
}
// Scene 4: "resume"
for (let c = 0; c < 6; c++) addClick(17.75 + c * (7 / 60));
// Scene 5: 6 queries every 2.0s starting at 25.5s
const lens = [6, 9, 7, 7, 5, 8];
lens.forEach((len, idx) => {
  const base = 25.5 + idx * 2.0;
  for (let c = 0; c < len; c++) addClick(base + c * (4 / 60));
});

// Write 16-bit PCM WAV
const buf = Buffer.alloc(44 + numSamples * 4);
buf.write("RIFF", 0);
buf.writeUInt32LE(36 + numSamples * 4, 4);
buf.write("WAVE", 8);
buf.write("fmt ", 12);
buf.writeUInt32LE(16, 16);
buf.writeUInt16LE(1, 20);
buf.writeUInt16LE(2, 22);
buf.writeUInt32LE(sampleRate, 24);
buf.writeUInt32LE(sampleRate * 4, 28);
buf.writeUInt16LE(4, 32);
buf.writeUInt16LE(16, 34);
buf.write("data", 36);
buf.writeUInt32LE(numSamples * 4, 40);

for (let i = 0; i < numSamples; i++) {
  const l = Math.max(-1, Math.min(1, left[i]));
  const r = Math.max(-1, Math.min(1, right[i]));
  buf.writeInt16LE(Math.round(l * 32767), 44 + i * 4);
  buf.writeInt16LE(Math.round(r * 32767), 44 + i * 4 + 2);
}

fs.mkdirSync("out", { recursive: true });
fs.writeFileSync("out/audio_v2.wav", buf);
console.log("Generated out/audio_v2.wav (" + (buf.length / 1024 / 1024).toFixed(2) + " MB)");

(
// 山海灵阵 — bgm_defeat：失败短乐句（约 5.2 秒）
// E 羽五声（E G A B D），低沉下行：闷锣 + 暗色下沉铺底 + 古筝叹息下滑 + 箫笛式下行 + 丧钟
var events, add, nid, phrase;
var master, gong, zheng, dizi, pad, bell, drum, sub;

events = [];
nid = 1000;

master = SynthDef(\shBgmDefeatMaster, { |bus=16, gain=1.1|
	var sig = In.ar(bus, 2);
	Out.ar(0, (sig * gain).tanh * 0.94);
});

// 低沉闷锣
gong = SynthDef(\shDefGong, { |out=16, freq=82.41, amp=0.26, dur=3.4, pan=0.0|
	var ratios, sig, air;
	ratios = [1, 1.41, 1.93, 2.39, 2.96, 3.62, 4.35];
	sig = Mix.new(Array.fill(7, { |k|
		var f, a, d;
		f = freq * ratios[k];
		a = 1 / (1 + (k * 0.8));
		d = dur * (1 - (k * 0.075));
		SinOsc.ar(f, 0, a) * EnvGen.kr(Env.perc(0.008 + (k * 0.004), d, 1, -3))
	}));
	air = BPF.ar(WhiteNoise.ar(1), freq * 6.5, 1.4) * EnvGen.kr(Env.perc(0.006, 0.4, 1, -5));
	sig = (sig * 0.34) + (air * 0.4);
	Out.ar(out, Pan2.ar(sig * amp, pan));
});

// 古筝（缓慢、带尾音下沉“叹息”）
zheng = SynthDef(\shDefZheng, { |out=16, freq=293.66, amp=0.19, pan=0.0, dur=1.2, bright=0.8|
	var bend, pluck, tone, sig;
	bend = 1 - (0.008 * EnvGen.kr(Env([0, 0, 1], [0.03, dur * 0.5], [0, 1])));
	tone = Mix.new(Array.fill(6, { |k|
		var kk, f, a, d;
		kk = k + 1;
		f = freq * kk * (1 + (0.0004 * kk * kk)) * bend;
		a = 1 / (1 + (kk * 0.95));
		a = a * (1 + (0.12 * bright * (k % 2)));
		d = dur / (1 + (k * 0.28));
		SinOsc.ar(f, 0, a) * EnvGen.kr(Env.perc(0.002, d, 1, -3))
	}));
	pluck = BPF.ar(WhiteNoise.ar(1), freq * 2.8, 1.0) * EnvGen.kr(Env.perc(0.001, 0.022));
	sig = (tone * 0.55) + (pluck * 0.3 * bright);
	Out.ar(out, Pan2.ar(sig * amp, pan));
});

// 笛/箫式悲音（低揉音、气声更重）
dizi = SynthDef(\shDefDizi, { |out=16, freq=329.63, amp=0.15, pan= -0.08, dur=0.6, vib=4.6|
	var env, scoop, vibrato, f, tone, breath, sig;
	env = EnvGen.kr(Env.linen(0.07, dur * 0.58, dur * 0.36, 1, -3), doneAction: 2);
	scoop = 1 + (0.02 * EnvGen.kr(Env([0, 1, 0], [0.06, 0.12], [2, -2])));
	vibrato = 1 + (0.009 * EnvGen.kr(Env.linen(dur * 0.28, dur * 0.42, dur * 0.3)) * SinOsc.kr(vib, 0));
	f = freq * scoop * vibrato;
	tone = SinOsc.ar(f, 0, 0.62)
		+ (SinOsc.ar(f * 2, 0, 0.14) * (0.7 + (0.3 * SinOsc.kr(vib * 0.5, 0))))
		+ SinOsc.ar(f * 3, 0, 0.035);
	breath = (BPF.ar(WhiteNoise.ar(1), freq * 2, 1.6) * 0.4) + (HPF.ar(WhiteNoise.ar(0.3), 4000) * 0.65);
	sig = (tone + (breath * 0.45)) * env;
	Out.ar(out, Pan2.ar(sig * amp, pan));
});

// 暗色下沉铺底（滤波器缓慢关闭）
pad = SynthDef(\shDefPad, { |out=16, freq=82.41, amp=0.34, dur=4.8, cutoff=720, atk=0.09, rel=0.58|
	var env, cut, l, r, sigl, sigr;
	env = EnvGen.kr(Env.linen(dur * atk, dur * (1 - atk - rel), dur * rel, 1, -3), doneAction: 2);
	cut = cutoff * (0.35 + (0.65 * EnvGen.kr(Env([1, 0.55], [dur * 0.8], [-2]))));
	l = Saw.ar(freq * 0.995, 0.36) + Saw.ar(freq * 1.006, 0.25) + Saw.ar(freq * 2.003, 0.1) + SinOsc.ar(freq * 0.5, 0, 0.36);
	r = Saw.ar(freq * 0.996, 0.36) + Saw.ar(freq * 1.007, 0.25) + Saw.ar(freq * 1.997, 0.1) + SinOsc.ar(freq * 0.5, 0, 0.36);
	sigl = LPF.ar(l, cut) * env * amp * 0.22;
	sigr = LPF.ar(r, cut) * env * amp * 0.22;
	Out.ar(out, [sigl, sigr]);
});

// 低音钟（FM，低沉长余音）
bell = SynthDef(\shDefBell, { |out=16, freq=329.63, amp=0.06, pan=0.0, decay=2.4, ratio=1.41, index=1.6|
	var env, mod, sig;
	env = EnvGen.kr(Env.perc(0.004, decay, 1, -4), doneAction: 2);
	mod = SinOsc.ar(freq * ratio, 0, freq * index * EnvGen.kr(Env.perc(0.002, decay * 0.25, 1, -3)));
	sig = SinOsc.ar(freq + mod, 0, 1) * env;
	sig = sig + (SinOsc.ar(freq * 2.01, 0, 0.2) * EnvGen.kr(Env.perc(0.004, decay * 0.45, 1, -4)));
	Out.ar(out, Pan2.ar(sig * amp, pan));
});

// 低音闷鼓
drum = SynthDef(\shDefDrum, { |out=16, amp=0.4, freq=72|
	var env, body, noise, sig;
	env = EnvGen.kr(Env.perc(0.006, 0.5, 1, -3), doneAction: 2);
	body = SinOsc.ar(freq * (1 + (0.9 * EnvGen.kr(Env([0, 1, 0], [0.008, 0.16], [-6, -4])))), 0, 1);
	noise = BPF.ar(WhiteNoise.ar(0.7), 500, 0.9) * EnvGen.kr(Env.perc(0.002, 0.05));
	sig = (body * env) + (noise * 0.35);
	Out.ar(out, sig * amp);
});

// 极低频氛围下沉
sub = SynthDef(\shDefSub, { |out=16, freq=41.2, amp=0.5, dur=4.8|
	var env, sig;
	env = EnvGen.kr(Env.linen(dur * 0.25, dur * 0.35, dur * 0.4, 1, -2), doneAction: 2);
	sig = (SinOsc.ar(freq, 0, 0.7) + SinOsc.ar(freq * 2.0, 0, 0.3)) * env;
	Out.ar(out, sig * amp);
});

[master, gong, zheng, dizi, pad, bell, drum, sub].do { |d|
	events = events.add([0, [\d_recv, d.asBytes]]);
};
events = events.add([0.001, [\s_new, \shBgmDefeatMaster, 9999, 0, 0, \bus, 16, \gain, 1.1]]);

add = { |t, dn, args|
	nid = nid + 1;
	events = events.add([t, [\s_new, dn, nid, 0, 0] ++ args]);
};

// ---------- 1) 开场闷锣 + 低音闷鼓 ----------
add.value(0.01, \shDefGong, [\freq, 82.41, \amp, 0.25, \dur, 3.3, \pan, 0.0]);
add.value(0.01, \shDefDrum, [\amp, 0.42, \freq, 72]);
add.value(2.45, \shDefDrum, [\amp, 0.3, \freq, 66]);
// 结尾余韵轻锣
add.value(2.5, \shDefGong, [\freq, 98.0, \amp, 0.1, \dur, 2.0, \pan, 0.0]);

// ---------- 2) 极低频氛围 + 暗色小调铺底（E 小调五声） ----------
add.value(0.02, \shDefSub, [\freq, 41.2, \amp, 0.42, \dur, 4.8]);
[82.41, 123.47, 164.81, 196.0, 246.94].do { |f, i|
	add.value(0.02 + (i * 0.02), \shDefPad, [\freq, f, \amp, 0.34, \dur, 4.8, \cutoff, 720, \atk, 0.09, \rel, 0.58]);
};
// 高音区一缕将散的灵光（失谐减弱、缓慢收束）
[329.63, 392.0, 493.88].do { |f|
	add.value(0.55, \shDefPad, [\freq, f, \amp, 0.17, \dur, 4.1, \cutoff, 1250, \atk, 0.22, \rel, 0.62]);
};

// ---------- 3) 古筝下行叹息（E 羽五声） ----------
// [起始秒, MIDI, 时值秒, 音量]
phrase = [
	[0.18, 71, 1.05, 0.2], [0.62, 69, 1.0, 0.19], [1.05, 67, 1.1, 0.18],
	[1.55, 64, 1.3, 0.18], [2.08, 62, 1.0, 0.17], [2.6, 59, 2.3, 0.16]
];
phrase.do { |n, i|
	var pan = -0.18 + (i * 0.07);
	add.value(n[0], \shDefZheng, [\freq, n[1].midicps, \amp, n[3], \pan, pan, \dur, n[2], \bright, 0.8]);
};
// 最低的空弦收尾（E3）
add.value(2.92, \shDefZheng, [\freq, 52.midicps, \amp, 0.15, \pan, 0.05, \dur, 2.2, \bright, 0.65]);

// ---------- 4) 箫笛式下行悲音 ----------
// [起始秒, MIDI, 总时长秒]
[
	[0.55, 76, 0.34], [0.92, 74, 0.34], [1.28, 71, 0.48], [1.78, 69, 0.44],
	[2.24, 67, 0.52], [2.78, 64, 1.15]
].do { |n|
	add.value(n[0], \shDefDizi, [\freq, n[1].midicps, \dur, n[2], \amp, 0.15, \pan, -0.08, \vib, 4.6]);
};

// ---------- 5) 低沉丧钟（E3 + B3，长余音） ----------
add.value(2.4, \shDefBell, [\freq, 164.81, \amp, 0.075, \pan, 0.15, \decay, 2.45, \ratio, 1.41, \index, 1.5]);
add.value(2.46, \shDefBell, [\freq, 246.94, \amp, 0.05, \pan, -0.2, \decay, 2.3, \ratio, 1.41, \index, 1.2]);

Score(events)
)

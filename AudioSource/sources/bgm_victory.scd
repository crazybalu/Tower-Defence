(
// 山海灵阵 — bgm_victory：胜利短乐句（约 5 秒）
// G 宫五声（G A B D E），明亮上扬：铜锣 + 战鼓滚奏 + 古筝刮奏 + 笛子凯歌 + 灵幻铺底/钟磬
var events, add, nid, addAt, gliss, phrase;
var master, gong, zheng, dizi, pad, bell, drum;

events = [];
nid = 1000;

master = SynthDef(\shBgmVictoryMaster, { |bus=16, gain=1.45|
	var sig = In.ar(bus, 2);
	Out.ar(0, (sig * gain).tanh * 0.94);
});

gong = SynthDef(\shVicGong, { |out=16, freq=130.81, amp=0.2, dur=2.2, pan=0.0|
	var ratios, sig, air;
	ratios = [1, 1.5, 2.0, 2.67, 3.33, 4.16, 5.2, 6.4];
	sig = Mix.new(Array.fill(8, { |k|
		var f, a, d;
		f = freq * ratios[k];
		a = 1 / (1 + (k * 0.7));
		d = dur * (1 - (k * 0.075));
		SinOsc.ar(f, 0, a) * EnvGen.kr(Env.perc(0.004 + (k * 0.003), d, 1, -4))
	}));
	air = BPF.ar(WhiteNoise.ar(1), freq * 14, 1.0) * EnvGen.kr(Env.perc(0.003, 0.3, 1, -5));
	sig = (sig * 0.34) + (air * 0.55);
	Out.ar(out, Pan2.ar(sig * amp, pan));
});

zheng = SynthDef(\shVicZheng, { |out=16, freq=392.0, amp=0.18, pan=0.0, dur=1.2, bright=1.2|
	var bend, pluck, tone, sig;
	bend = 1 + (0.008 * EnvGen.kr(Env([0, 1, 0], [0.025, 0.2], [2, -3])));
	tone = Mix.new(Array.fill(6, { |k|
		var kk, f, a, d;
		kk = k + 1;
		f = freq * kk * (1 + (0.0004 * kk * kk)) * bend;
		a = 1 / (1 + (kk * 0.8));
		a = a * (1 + (0.16 * bright * (k % 2)));
		d = dur / (1 + (k * 0.34));
		SinOsc.ar(f, 0, a) * EnvGen.kr(Env.perc(0.0015, d, 1, -4))
	}));
	pluck = BPF.ar(WhiteNoise.ar(1), freq * 3.2, 0.9) * EnvGen.kr(Env.perc(0.0008, 0.018));
	sig = (tone * 0.55) + (pluck * 0.35 * bright);
	Out.ar(out, Pan2.ar(sig * amp, pan));
});

dizi = SynthDef(\shVicDizi, { |out=16, freq=587.33, amp=0.16, pan=0.08, dur=0.5, vib=5.4|
	var env, scoop, vibrato, f, tone, breath, sig;
	env = EnvGen.kr(Env.linen(0.04, dur * 0.62, dur * 0.36, 1, -3), doneAction: 2);
	scoop = 1 + (0.015 * EnvGen.kr(Env([0, 1, 0], [0.03, 0.07], [2, -2])));
	vibrato = 1 + (0.007 * EnvGen.kr(Env.linen(dur * 0.3, dur * 0.4, dur * 0.3)) * SinOsc.kr(vib, 0));
	f = freq * scoop * vibrato;
	tone = SinOsc.ar(f, 0, 0.62)
		+ (SinOsc.ar(f * 2, 0, 0.16) * (0.7 + (0.3 * SinOsc.kr(vib * 0.5, 0))))
		+ SinOsc.ar(f * 3, 0, 0.05);
	breath = (BPF.ar(WhiteNoise.ar(1), freq * 2, 1.8) * 0.35) + (HPF.ar(WhiteNoise.ar(0.3), 5000) * 0.6);
	sig = (tone + (breath * 0.4)) * env;
	Out.ar(out, Pan2.ar(sig * amp, pan));
});

// 明亮铺底（慢起慢收）
pad = SynthDef(\shVicPad, { |out=16, freq=293.66, amp=0.3, dur=4.5, cutoff=1900, atk=0.07, rel=0.52|
	var env, l, r, sigl, sigr;
	env = EnvGen.kr(Env.linen(dur * atk, dur * (1 - atk - rel), dur * rel, 1, -3), doneAction: 2);
	l = Saw.ar(freq * 0.997, 0.32) + Saw.ar(freq * 1.004, 0.24) + SinOsc.ar(freq * 0.5, 0, 0.3);
	r = Saw.ar(freq * 0.998, 0.32) + Saw.ar(freq * 1.005, 0.24) + SinOsc.ar(freq * 2.0, 0, 0.08);
	sigl = LPF.ar(l, cutoff) * env * amp * 0.2;
	sigr = LPF.ar(r, cutoff) * env * amp * 0.2;
	Out.ar(out, [sigl, sigr]);
});

bell = SynthDef(\shVicBell, { |out=16, freq=1174.66, amp=0.055, pan=0.0, decay=0.6, ratio=2.0, index=1.1|
	var env, mod, sig;
	env = EnvGen.kr(Env.perc(0.002, decay, 1, -5), doneAction: 2);
	mod = SinOsc.ar(freq * ratio, 0, freq * index * EnvGen.kr(Env.perc(0.001, decay * 0.3, 1, -4)));
	sig = SinOsc.ar(freq + mod, 0, 1) * env;
	sig = sig + (SinOsc.ar(freq * 2.0, 0, 0.22) * EnvGen.kr(Env.perc(0.002, decay * 0.5, 1, -5)));
	Out.ar(out, Pan2.ar(sig * amp, pan));
});

drum = SynthDef(\shVicDrum, { |out=16, amp=0.38, freq=92|
	var env, body, skin, noise, sig;
	env = EnvGen.kr(Env.perc(0.004, 0.34, 1, -4), doneAction: 2);
	body = SinOsc.ar(freq * (1 + (1.0 * EnvGen.kr(Env([0, 1, 0], [0.006, 0.11], [-8, -5])))), 0, 1);
	skin = SinOsc.ar(freq * 1.52 * (1 + (0.4 * EnvGen.kr(Env([0, 1, 0], [0.004, 0.05])))), 0, 0.35);
	noise = BPF.ar(WhiteNoise.ar(0.8), 1500, 1.0) * EnvGen.kr(Env.perc(0.001, 0.026));
	sig = ((body + skin) * env) + (noise * 0.5);
	Out.ar(out, sig * amp);
});

[master, gong, zheng, dizi, pad, bell, drum].do { |d|
	events = events.add([0, [\d_recv, d.asBytes]]);
};
events = events.add([0.001, [\s_new, \shBgmVictoryMaster, 9999, 0, 0, \bus, 16, \gain, 1.45]]);

add = { |t, dn, args|
	nid = nid + 1;
	events = events.add([t, [\s_new, dn, nid, 0, 0] ++ args]);
};

// ---------- 1) 铜锣 + 战鼓：开场报喜 ----------
add.value(0.01, \shVicGong, [\freq, 130.81, \amp, 0.2, \dur, 2.1, \pan, 0.0]);
[0.01, 0.11, 0.2, 0.29, 0.38].do { |t, i|
	add.value(t, \shVicDrum, [\amp, 0.16 + (i * 0.05), \freq, 98 + (i * 3)]);
};
add.value(0.56, \shVicDrum, [\amp, 0.44, \freq, 90]);
add.value(1.58, \shVicDrum, [\amp, 0.36, \freq, 88]);
add.value(2.72, \shVicDrum, [\amp, 0.4, \freq, 84]);

// ---------- 2) 明亮灵幻铺底（G 大调五声：G2 G3 D4 G4 B4 + 高八度泛音） ----------
[98.0, 196.0, 293.66, 392.0, 493.88].do { |f|
	add.value(0.01, \shVicPad, [\freq, f, \amp, 0.3, \dur, 4.5, \cutoff, 1900, \atk, 0.07, \rel, 0.52]);
};
[587.33, 783.99, 987.77].do { |f|
	add.value(0.5, \shVicPad, [\freq, f, \amp, 0.2, \dur, 3.9, \cutoff, 3200, \atk, 0.14, \rel, 0.6]);
};

// ---------- 3) 古筝上行刮奏 + 分解和弦 ----------
gliss = [67, 69, 71, 74, 76, 79, 81, 83, 86, 88, 91];
gliss.do { |midi, i|
	var t = 0.06 + (i * 0.052);
	var a = 0.11 + (i * 0.007);
	var pan = -0.4 + (i * 0.08);
	add.value(t, \shVicZheng, [\freq, midi.midicps, \amp, a, \pan, pan, \dur, 0.85, \bright, 1.15]);
};
// 终止和弦（0.95s）与第二次高音刮奏（1.75s 起）
[67, 74, 79, 83, 86].do { |midi, i|
	add.value(0.95 + (i * 0.018), \shVicZheng, [\freq, midi.midicps, \amp, 0.2, \pan, -0.3 + (i * 0.15), \dur, 1.9, \bright, 1.2]);
};
[86, 91, 95, 98, 95, 91, 86].do { |midi, i|
	add.value(1.75 + (i * 0.07), \shVicZheng, [\freq, midi.midicps, \amp, 0.1, \pan, 0.35 - (i * 0.1), \dur, 0.7, \bright, 0.9]);
};
// 定音和弦（2.75s）：G 宫主和弦，渐弱收束
[55, 67, 74, 79, 83, 86].do { |midi, i|
	add.value(2.75 + (i * 0.025), \shVicZheng, [\freq, midi.midicps, \amp, 0.19 - (i * 0.02), \pan, -0.3 + (i * 0.12), \dur, 2.0 - (i * 0.12), \bright, 1.1]);
};

// ---------- 4) 笛子凯歌旋律（G 宫五声上行） ----------
// [起始秒, MIDI, 总时长秒]
phrase = [
	[0.2, 69, 0.28], [0.48, 71, 0.22], [0.7, 74, 0.32], [1.02, 76, 0.26],
	[1.28, 79, 0.42], [1.7, 81, 0.5], [2.2, 83, 0.3], [2.5, 81, 0.34], [2.84, 79, 1.05]
];
phrase.do { |n|
	add.value(n[0], \shVicDizi, [\freq, n[1].midicps, \dur, n[2], \amp, 0.16, \pan, 0.08, \vib, 5.4]);
};

// ---------- 5) 灵幻钟磬：明亮上行琶音 + 终止长音 ----------
[86, 91, 95, 98, 103, 98, 95, 91].do { |midi, i|
	var t = 1.6 + (i * 0.17);
	var pan = if (i.even, { -0.5 }, { 0.5 });
	add.value(t, \shVicBell, [\freq, midi.midicps, \amp, 0.055, \pan, pan, \decay, 0.65, \ratio, 2.0, \index, 1.0]);
	if ((t + 0.34 + 0.2) < 4.9) {
		add.value(t + 0.34, \shVicBell, [\freq, midi.midicps, \amp, 0.02, \pan, 0 - pan, \decay, 0.55, \ratio, 2.0, \index, 1.0]);
	};
};
add.value(2.75, \shVicBell, [\freq, 98.midicps, \amp, 0.06, \pan, 0.0, \decay, 1.35, \ratio, 2.0, \index, 1.0]);
add.value(2.86, \shVicBell, [\freq, 103.midicps, \amp, 0.045, \pan, -0.2, \decay, 1.25, \ratio, 2.0, \index, 1.0]);

Score(events)
)

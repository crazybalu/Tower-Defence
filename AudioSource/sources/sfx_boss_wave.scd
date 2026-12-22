(
// 山海灵阵 — sfx_boss_wave：首领波警报号角（约 1.2s，单声道 48kHz）
// 低沉闷锣 + 两段式低音铜管号角（D2+A2 → D2+Ab2+D3 三全音紧张） + 战鼓连击 + 升腾气声
var events, add, nid, master, horn, gong, drum, riser;

events = [];
nid = 1000;

master = SynthDef(\shSfxBossWaveMaster, { |bus=16, gain=1.1|
	var sig = In.ar(bus, 1);
	Out.ar(0, (sig * gain).tanh * 0.95);
});

// 低音铜管号角
horn = SynthDef(\shSfxBossHorn, { |out=16, freq=73.42, amp=0.26, dur=0.42, cut=900, atk=0.05, rel=0.28, vib=4.6|
	var env, f, cutEnv, osc, sig;
	env = EnvGen.kr(Env.linen(atk, dur * (1 - atk - rel), dur * rel, 1, -2), doneAction: 2);
	f = freq * (1 + (0.008 * EnvGen.kr(Env.linen(atk, dur * 0.4, dur * 0.5)) * SinOsc.kr(vib, 0)));
	cutEnv = cut * (0.5 + (0.5 * EnvGen.kr(Env.linen(atk, dur * 0.3, dur * 0.55))));
	osc = Saw.ar(f * 0.995, 0.46) + Saw.ar(f * 1.005, 0.46) + Pulse.ar(f, 0.36, 0.3) + SinOsc.ar(f * 0.5, 0, 0.35);
	sig = LPF.ar(osc, cutEnv) * env;
	Out.ar(out, sig * amp);
});

// 低沉闷锣
gong = SynthDef(\shSfxBossGong, { |out=16, freq=73.42, amp=0.26, dur=1.05|
	var ratios, sig, air;
	ratios = [1, 1.41, 1.93, 2.39, 2.96, 3.62, 4.35, 5.1];
	sig = Mix.new(Array.fill(8, { |k|
		var f, a, d;
		f = freq * ratios[k];
		a = 1 / (1 + (k * 0.75));
		d = dur * (1 - (k * 0.07));
		SinOsc.ar(f, 0, a) * EnvGen.kr(Env.perc(0.006 + (k * 0.003), d, 1, -3))
	}));
	air = BPF.ar(WhiteNoise.ar(1), freq * 7, 1.3) * EnvGen.kr(Env.perc(0.004, 0.3, 1, -5));
	sig = (sig * 0.34) + (air * 0.42);
	Out.ar(out, sig * amp);
});

// 战鼓
drum = SynthDef(\shSfxBossDrum, { |out=16, amp=0.4, freq=74|
	var env, body, skin, noise, sig;
	env = EnvGen.kr(Env.perc(0.004, 0.34, 1, -4), doneAction: 2);
	body = SinOsc.ar(freq * (1 + (1.15 * EnvGen.kr(Env([0, 1, 0], [0.006, 0.12], [-8, -5])))), 0, 1);
	skin = SinOsc.ar(freq * 1.5 * (1 + (0.45 * EnvGen.kr(Env([0, 1, 0], [0.004, 0.055])))), 0, 0.38);
	noise = BPF.ar(WhiteNoise.ar(0.85), 1200, 1.0) * EnvGen.kr(Env.perc(0.001, 0.03));
	sig = ((body + skin) * env) + (noise * 0.55);
	Out.ar(out, sig * amp);
});

// 升腾气声（推向第二段）
riser = SynthDef(\shSfxBossWaveRiser, { |out=16, amp=0.13, dur=0.34|
	var env, sweep, sig;
	env = EnvGen.kr(Env.linen(dur * 0.3, dur * 0.2, dur * 0.5, 1, 2), doneAction: 2);
	sweep = EnvGen.kr(Env([450, 4200], [dur * 0.9], [3]));
	sig = BPF.ar(WhiteNoise.ar(1), sweep, 1.8) * 2.2 * env;
	Out.ar(out, sig * amp);
});

[master, horn, gong, drum, riser].do { |d| events = events.add([0, [\d_recv, d.asBytes]]); };
events = events.add([0.0005, [\s_new, \shSfxBossWaveMaster, 9999, 0, 0, \bus, 16, \gain, 1.1]]);

add = { |t, dn, args|
	nid = nid + 1;
	events = events.add([t, [\s_new, dn, nid, 0, 0] ++ args]);
};

// 开场闷锣与低音号角第一段（D2 + A2 + D3）
add.value(0.004, \shSfxBossGong, [\freq, 73.42, \amp, 0.24, \dur, 1.02]);
add.value(0.004, \shSfxBossHorn, [\freq, 73.42, \amp, 0.26, \dur, 0.4, \cut, 900, \atk, 0.05, \rel, 0.3]);
add.value(0.004, \shSfxBossHorn, [\freq, 110.0, \amp, 0.18, \dur, 0.4, \cut, 1050, \atk, 0.05, \rel, 0.3]);
add.value(0.004, \shSfxBossHorn, [\freq, 146.83, \amp, 0.13, \dur, 0.4, \cut, 1200, \atk, 0.055, \rel, 0.3]);

// 升腾气声 + 战鼓连击
add.value(0.12, \shSfxBossWaveRiser, [\amp, 0.13, \dur, 0.34]);
add.value(0.004, \shSfxBossDrum, [\amp, 0.42, \freq, 72]);
add.value(0.155, \shSfxBossDrum, [\amp, 0.26, \freq, 80]);
add.value(0.30, \shSfxBossDrum, [\amp, 0.3, \freq, 78]);

// 第二段：D2 + Ab2（三全音）+ D3 + A3，滤波器更亮，音更长
add.value(0.46, \shSfxBossHorn, [\freq, 73.42, \amp, 0.28, \dur, 0.64, \cut, 1500, \atk, 0.055, \rel, 0.3]);
add.value(0.46, \shSfxBossHorn, [\freq, 103.83, \amp, 0.2, \dur, 0.64, \cut, 1450, \atk, 0.055, \rel, 0.3]);
add.value(0.46, \shSfxBossHorn, [\freq, 146.83, \amp, 0.16, \dur, 0.64, \cut, 1750, \atk, 0.06, \rel, 0.3]);
add.value(0.46, \shSfxBossHorn, [\freq, 220.0, \amp, 0.08, \dur, 0.6, \cut, 1900, \atk, 0.07, \rel, 0.3]);
add.value(0.46, \shSfxBossDrum, [\amp, 0.42, \freq, 68]);
add.value(0.62, \shSfxBossDrum, [\amp, 0.22, \freq, 80]);
add.value(0.76, \shSfxBossDrum, [\amp, 0.25, \freq, 76]);
add.value(0.46, \shSfxBossGong, [\freq, 98.0, \amp, 0.1, \dur, 0.62]);

Score(events)
)

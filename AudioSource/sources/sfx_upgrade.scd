(
// 山海灵阵 — sfx_upgrade：升级（上升五声音阶，约 0.6s，单声道 48kHz）
// D 宫五声上行：D5 E5 F#5 A5 B5 D6，钟磬音色逐级抬升 + 上升气流
var events, add, nid, master, note, sweep, air;

events = [];
nid = 1000;

master = SynthDef(\shSfxUpgradeMaster, { |bus=16, gain=4.2|
	var sig = In.ar(bus, 1);
	Out.ar(0, (sig * gain).tanh * 0.95);
});

// 升级音阶单音（FM 钟磬 + 二次谐波）
note = SynthDef(\shSfxUpNote, { |out=16, freq=587.33, amp=0.17, decay=0.2, ratio=2.0, index=1.2|
	var env, mod, sig;
	env = EnvGen.kr(Env.perc(0.002, decay, 1, -5), doneAction: 2);
	mod = SinOsc.ar(freq * ratio, 0, freq * index * EnvGen.kr(Env.perc(0.001, decay * 0.4, 1, -4)));
	sig = SinOsc.ar(freq + mod, 0, 0.85)
		+ (SinOsc.ar(freq * 2.0, 0, 0.22) * EnvGen.kr(Env.perc(0.002, decay * 0.55, 1, -5)));
	sig = sig * env;
	Out.ar(out, sig * amp);
});

// 上升滑动正弦（灵光升腾）
sweep = SynthDef(\shSfxUpSweep, { |out=16, amp=0.085, f0=280, f1=1500, dur=0.36|
	var env, f, sig;
	env = EnvGen.kr(Env.linen(0.03, dur * 0.5, dur * 0.45, 1, -2), doneAction: 2);
	f = EnvGen.kr(Env([f0, f1], [dur * 0.92], [3]));
	sig = (SinOsc.ar(f, 0, 0.8) + (SinOsc.ar(f * 2.0, 0, 0.18))) * env;
	Out.ar(out, sig * amp);
});

// 上升气声
air = SynthDef(\shSfxUpAir, { |out=16, amp=0.085, dur=0.42|
	var env, sweepF, sig;
	env = EnvGen.kr(Env.linen(0.05, dur * 0.4, dur * 0.5, 1, -2), doneAction: 2);
	sweepF = EnvGen.kr(Env([1800, 6500], [dur * 0.9], [2]));
	sig = BPF.ar(WhiteNoise.ar(1), sweepF, 1.8) * 1.8 * env;
	Out.ar(out, sig * amp);
});

[master, note, sweep, air].do { |d| events = events.add([0, [\d_recv, d.asBytes]]); };
events = events.add([0.0005, [\s_new, \shSfxUpgradeMaster, 9999, 0, 0, \bus, 16, \gain, 4.2]]);

add = { |t, dn, args|
	nid = nid + 1;
	events = events.add([t, [\s_new, dn, nid, 0, 0] ++ args]);
};

// 上升气流与圣光
add.value(0.004, \shSfxUpSweep, [\amp, 0.08, \f0, 280, \f1, 1500, \dur, 0.36]);
add.value(0.004, \shSfxUpAir, [\amp, 0.085, \dur, 0.42]);

// D 宫五声上行六音（D5 E5 F#5 A5 B5 D6）
[587.33, 659.25, 739.99, 880.0, 987.77, 1174.66].do { |f, i|
	var t = 0.004 + (i * 0.068);
	var a = 0.155 + (i * 0.013);
	var dec = if (i == 5, { 0.2 }, { 0.17 });
	add.value(t, \shSfxUpNote, [\freq, f, \amp, a, \decay, dec, \ratio, 2.0, \index, 1.15]);
	// 每个音带一个高八度轻声泛音，增强“升级”闪耀感
	if (i >= 3) {
		add.value(t + 0.035, \shSfxUpNote, [\freq, f * 2, \amp, a * 0.32, \decay, dec * 0.8, \ratio, 2.5, \index, 0.7]);
	};
};
// 收尾高音光点
add.value(0.39, \shSfxUpNote, [\freq, 2349.32, \amp, 0.06, \decay, 0.16, \ratio, 2.4, \index, 0.7]);

Score(events)
)

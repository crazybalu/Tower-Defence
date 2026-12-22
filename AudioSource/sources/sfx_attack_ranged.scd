(
// 山海灵阵 — sfx_attack_ranged：远程出手·灵气弹（约 0.2s，单声道 48kHz）
// 上滑灵气聚束音 + 气声弹道 + 高频灵光点
var events, add, nid, master, bolt, air, glint;

events = [];
nid = 1000;

master = SynthDef(\shSfxRangedMaster, { |bus=16, gain=2.15|
	var sig = In.ar(bus, 1);
	Out.ar(0, (sig * gain).tanh * 0.95);
});

// 灵气弹（频率上滑 + 二次谐波）
bolt = SynthDef(\shSfxRangedBolt, { |out=16, amp=0.34, f0=520, f1=1900, dur=0.12|
	var env, f, sig;
	env = EnvGen.kr(Env.perc(0.003, dur, 1, -3), doneAction: 2);
	f = EnvGen.kr(Env([f0, f1], [dur * 0.62], [4]));
	sig = SinOsc.ar(f, 0, 0.8)
		+ (SinOsc.ar(f * 2.0, 0, 0.26) * EnvGen.kr(Env.perc(0.002, dur * 0.6, 1, -4)))
		+ (SinOsc.ar(f * 0.5, 0, 0.22));
	sig = sig * env;
	Out.ar(out, sig * amp);
});

// 气声弹道（带通噪声上扫）
air = SynthDef(\shSfxRangedAir, { |out=16, amp=0.14, dur=0.1|
	var env, sweep, sig;
	env = EnvGen.kr(Env.perc(0.003, dur, 1, -3), doneAction: 2);
	sweep = EnvGen.kr(Env([1800, 6800], [dur * 0.8], [3]));
	sig = BPF.ar(WhiteNoise.ar(1), sweep, 1.6) * 2.4 * env;
	Out.ar(out, sig * amp);
});

// 高频灵光点
glint = SynthDef(\shSfxRangedGlint, { |out=16, freq=2793.83, amp=0.07, decay=0.08|
	var env, sig;
	env = EnvGen.kr(Env.perc(0.002, decay, 1, -5), doneAction: 2);
	sig = (SinOsc.ar(freq, 0, 0.8) + (SinOsc.ar(freq * 1.5, 0, 0.3))) * env;
	Out.ar(out, sig * amp);
});

[master, bolt, air, glint].do { |d| events = events.add([0, [\d_recv, d.asBytes]]); };
events = events.add([0.0005, [\s_new, \shSfxRangedMaster, 9999, 0, 0, \bus, 16, \gain, 2.15]]);

add = { |t, dn, args|
	nid = nid + 1;
	events = events.add([t, [\s_new, dn, nid, 0, 0] ++ args]);
};

add.value(0.004, \shSfxRangedBolt, [\amp, 0.34, \f0, 520, \f1, 1900, \dur, 0.12]);
add.value(0.004, \shSfxRangedAir, [\amp, 0.14, \dur, 0.1]);
add.value(0.052, \shSfxRangedGlint, [\freq, 2793.83, \amp, 0.065, \decay, 0.085]);
// 出手后的轻微低频“弹射”支撑
add.value(0.004, \shSfxRangedGlint, [\freq, 196.0, \amp, 0.16, \decay, 0.055]);

Score(events)
)

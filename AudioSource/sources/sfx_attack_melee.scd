(
// 山海灵阵 — sfx_attack_melee：近战挥击（约 0.2s，单声道 48kHz）
// 兵刃破风扫频 + 金属清鸣 + 低频发力
var events, add, nid, master, whoosh, ring, body;

events = [];
nid = 1000;

master = SynthDef(\shSfxMeleeMaster, { |bus=16, gain=1.85|
	var sig = In.ar(bus, 1);
	Out.ar(0, (sig * gain).tanh * 0.95);
});

// 破风噪声（带通中心先升后降）
whoosh = SynthDef(\shSfxMeleeWhoosh, { |out=16, amp=0.5, dur=0.135|
	var env, center, sig;
	env = EnvGen.kr(Env.new([0, 1, 0.32, 0], [0.03, 0.05, dur - 0.08], [2, -1, -3]), doneAction: 2);
	center = EnvGen.kr(Env([600, 3400, 900], [0.045, dur - 0.045], [2, -2]));
	sig = BPF.ar(WhiteNoise.ar(1), center, 1.05) * 2.1 * env;
	Out.ar(out, sig * amp);
});

// 金属兵刃清鸣（FM）
ring = SynthDef(\shSfxMeleeRing, { |out=16, freq=2300, amp=0.13, decay=0.07|
	var env, mod, sig;
	env = EnvGen.kr(Env.perc(0.0015, decay, 1, -5), doneAction: 2);
	mod = SinOsc.ar(freq * 1.83, 0, freq * 0.7 * EnvGen.kr(Env.perc(0.001, 0.02, 1, -4)));
	sig = SinOsc.ar(freq + mod, 0, 1) * env;
	Out.ar(out, sig * amp);
});

// 低频发力
body = SynthDef(\shSfxMeleeBody, { |out=16, amp=0.24, f0=155, f1=70, dur=0.085|
	var env, f, sig;
	env = EnvGen.kr(Env.perc(0.004, dur, 1, -4), doneAction: 2);
	f = EnvGen.kr(Env([f0, f1], [dur * 0.7], [-2]));
	sig = SinOsc.ar(f, 0, 1) * env;
	Out.ar(out, sig * amp);
});

[master, whoosh, ring, body].do { |d| events = events.add([0, [\d_recv, d.asBytes]]); };
events = events.add([0.0005, [\s_new, \shSfxMeleeMaster, 9999, 0, 0, \bus, 16, \gain, 1.85]]);

add = { |t, dn, args|
	nid = nid + 1;
	events = events.add([t, [\s_new, dn, nid, 0, 0] ++ args]);
};

add.value(0.004, \shSfxMeleeWhoosh, [\amp, 0.5, \dur, 0.135]);
add.value(0.03, \shSfxMeleeRing, [\freq, 2300, \amp, 0.13, \decay, 0.07]);
add.value(0.004, \shSfxMeleeBody, [\amp, 0.24, \f0, 155, \f1, 70, \dur, 0.085]);

Score(events)
)

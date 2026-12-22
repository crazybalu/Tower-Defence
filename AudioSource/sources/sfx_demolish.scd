(
// 山海灵阵 — sfx_demolish：拆除（低沉短音，约 0.4s，单声道 48kHz）
// 低频下坠 + 闷响 + 尘土崩散噪声
var events, add, nid, master, drop, thud, dust, clunk;

events = [];
nid = 1000;

master = SynthDef(\shSfxDemolishMaster, { |bus=16, gain=1.6|
	var sig = In.ar(bus, 1);
	Out.ar(0, (sig * gain).tanh * 0.95);
});

// 低频下坠（160 → 45Hz）
drop = SynthDef(\shSfxDemDrop, { |out=16, amp=0.46, f0=150, f1=44, dur=0.28|
	var env, f, sig;
	env = EnvGen.kr(Env.perc(0.005, dur, 1, -3), doneAction: 2);
	f = EnvGen.kr(Env([f0, f1], [0.2], [-3]));
	sig = (SinOsc.ar(f, 0, 0.85) + (SinOsc.ar(f * 0.5, 0, 0.3))) * env;
	Out.ar(out, sig * amp);
});

// 低通噪声闷响
thud = SynthDef(\shSfxDemThud, { |out=16, amp=0.28, cutoff=1100, dur=0.16|
	var env, sig;
	env = EnvGen.kr(Env.perc(0.003, dur, 1, -4), doneAction: 2);
	sig = LPF.ar(WhiteNoise.ar(1), cutoff) * env;
	Out.ar(out, sig * amp);
});

// 崩散尘土（带通噪声缓慢收束）
dust = SynthDef(\shSfxDemDust, { |out=16, amp=0.13, dur=0.3|
	var env, sweep, sig;
	env = EnvGen.kr(Env.perc(0.02, dur, 1, -3), doneAction: 2);
	sweep = EnvGen.kr(Env([1400, 380], [dur * 0.85], [-2]));
	sig = BPF.ar(WhiteNoise.ar(1), sweep, 1.1) * 1.6 * env;
	Out.ar(out, sig * amp);
});

// 木石钝响（低 FM）
clunk = SynthDef(\shSfxDemClunk, { |out=16, freq=132, amp=0.2, decay=0.14|
	var env, mod, sig;
	env = EnvGen.kr(Env.perc(0.003, decay, 1, -4), doneAction: 2);
	mod = SinOsc.ar(freq * 1.41, 0, freq * 0.8 * EnvGen.kr(Env.perc(0.002, 0.06, 1, -4)));
	sig = SinOsc.ar(freq + mod, 0, 1) * env;
	Out.ar(out, sig * amp);
});

[master, drop, thud, dust, clunk].do { |d| events = events.add([0, [\d_recv, d.asBytes]]); };
events = events.add([0.0005, [\s_new, \shSfxDemolishMaster, 9999, 0, 0, \bus, 16, \gain, 1.6]]);

add = { |t, dn, args|
	nid = nid + 1;
	events = events.add([t, [\s_new, dn, nid, 0, 0] ++ args]);
};

add.value(0.004, \shSfxDemDrop, [\amp, 0.46, \f0, 150, \f1, 44, \dur, 0.28]);
add.value(0.004, \shSfxDemThud, [\amp, 0.28, \cutoff, 1100, \dur, 0.16]);
add.value(0.006, \shSfxDemClunk, [\freq, 132, \amp, 0.2, \decay, 0.14]);
add.value(0.02, \shSfxDemDust, [\amp, 0.13, \dur, 0.3]);
// 回落碎石细响（两个短促低通噪声点）
add.value(0.14, \shSfxDemThud, [\amp, 0.09, \cutoff, 600, \dur, 0.06]);
add.value(0.2, \shSfxDemThud, [\amp, 0.06, \cutoff, 500, \dur, 0.05]);

Score(events)
)

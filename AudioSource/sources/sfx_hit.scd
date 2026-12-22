(
// 山海灵阵 — sfx_hit：命中受击（约 0.15s，单声道 48kHz）
// 短促裂响 + 实体闷击 + 高频碎点
var events, add, nid, master, crack, body, knock;

events = [];
nid = 1000;

master = SynthDef(\shSfxHitMaster, { |bus=16, gain=1.85|
	var sig = In.ar(bus, 1);
	Out.ar(0, (sig * gain).tanh * 0.95);
});

// 裂响（带通白噪声）
crack = SynthDef(\shSfxHitCrack, { |out=16, amp=0.42, freq=1900, rq=0.9, dur=0.035|
	var env, sig;
	env = EnvGen.kr(Env.perc(0.0008, dur, 1, -4), doneAction: 2);
	sig = BPF.ar(WhiteNoise.ar(1), freq, rq) * 1.9 * env;
	Out.ar(out, sig * amp);
});

// 实体受击（正弦下滑）
body = SynthDef(\shSfxHitBody, { |out=16, amp=0.46, f0=230, f1=85, dur=0.095|
	var env, f, sig;
	env = EnvGen.kr(Env.perc(0.003, dur, 1, -4), doneAction: 2);
	f = EnvGen.kr(Env([f0, f1], [dur * 0.6], [-2]));
	sig = (SinOsc.ar(f, 0, 0.9) + (SinOsc.ar(f * 0.5, 0, 0.25))) * env;
	Out.ar(out, sig * amp);
});

// 低频木质闷点
knock = SynthDef(\shSfxHitKnock, { |out=16, amp=0.2, freq=320, dur=0.05|
	var env, sig;
	env = EnvGen.kr(Env.perc(0.002, dur, 1, -4), doneAction: 2);
	sig = LPF.ar(Pulse.ar(freq, 0.35, 0.7) + WhiteNoise.ar(0.3), 900) * env;
	Out.ar(out, sig * amp);
});

[master, crack, body, knock].do { |d| events = events.add([0, [\d_recv, d.asBytes]]); };
events = events.add([0.0005, [\s_new, \shSfxHitMaster, 9999, 0, 0, \bus, 16, \gain, 1.85]]);

add = { |t, dn, args|
	nid = nid + 1;
	events = events.add([t, [\s_new, dn, nid, 0, 0] ++ args]);
};

add.value(0.004, \shSfxHitCrack, [\amp, 0.42, \freq, 1900, \rq, 0.9, \dur, 0.035]);
add.value(0.004, \shSfxHitBody, [\amp, 0.46, \f0, 230, \f1, 85, \dur, 0.095]);
add.value(0.004, \shSfxHitKnock, [\amp, 0.2, \freq, 320, \dur, 0.05]);
// 高频碎点（空气感）
add.value(0.012, \shSfxHitCrack, [\amp, 0.11, \freq, 4800, \rq, 1.6, \dur, 0.018]);

Score(events)
)

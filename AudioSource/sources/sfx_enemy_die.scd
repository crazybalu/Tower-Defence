(
// 山海灵阵 — sfx_enemy_die：妖物消散（约 0.3s，单声道 48kHz）
// 下行妖气啸音 + 气化散开噪声 + 两点余烬灵光
var events, add, nid, master, wail, poof, spark;

events = [];
nid = 1000;

master = SynthDef(\shSfxDieMaster, { |bus=16, gain=2.45|
	var sig = In.ar(bus, 1);
	Out.ar(0, (sig * gain).tanh * 0.95);
});

// 下行妖气啸音（FM 下滑 + 颤鸣）
wail = SynthDef(\shSfxDieWail, { |out=16, amp=0.3, f0=560, f1=130, dur=0.24|
	var env, f, vibr, mod, sig;
	env = EnvGen.kr(Env.perc(0.01, dur, 1, -3), doneAction: 2);
	f = EnvGen.kr(Env([f0, f1], [dur * 0.85], [-2]));
	vibr = 1 + (0.02 * SinOsc.kr(22, 0) * EnvGen.kr(Env.perc(0.01, dur * 0.7)));
	mod = SinOsc.ar(f * 1.5, 0, f * 0.4 * EnvGen.kr(Env.perc(0.005, dur * 0.5, 1, -3)));
	sig = (SinOsc.ar((f * vibr) + mod, 0, 0.65) + (SinOsc.ar(f * 0.5, 0, 0.35))) * env;
	Out.ar(out, sig * amp);
});

// 气化散开（带通噪声下扫）
poof = SynthDef(\shSfxDiePoof, { |out=16, amp=0.22, dur=0.24|
	var env, sweep, sig;
	env = EnvGen.kr(Env.perc(0.012, dur, 1, -3), doneAction: 2);
	sweep = EnvGen.kr(Env([2800, 480], [dur * 0.85], [-2]));
	sig = BPF.ar(WhiteNoise.ar(1), sweep, 1.2) * 1.9 * env;
	Out.ar(out, sig * amp);
});

// 余烬灵光
spark = SynthDef(\shSfxDieSpark, { |out=16, freq=2093, amp=0.06, decay=0.085|
	var env, sig;
	env = EnvGen.kr(Env.perc(0.002, decay, 1, -5), doneAction: 2);
	sig = (SinOsc.ar(freq, 0, 0.8) + (SinOsc.ar(freq * 1.5, 0, 0.25))) * env;
	Out.ar(out, sig * amp);
});

[master, wail, poof, spark].do { |d| events = events.add([0, [\d_recv, d.asBytes]]); };
events = events.add([0.0005, [\s_new, \shSfxDieMaster, 9999, 0, 0, \bus, 16, \gain, 2.45]]);

add = { |t, dn, args|
	nid = nid + 1;
	events = events.add([t, [\s_new, dn, nid, 0, 0] ++ args]);
};

add.value(0.004, \shSfxDieWail, [\amp, 0.3, \f0, 560, \f1, 130, \dur, 0.24]);
add.value(0.006, \shSfxDiePoof, [\amp, 0.22, \dur, 0.24]);
add.value(0.07, \shSfxDieSpark, [\freq, 2093.0, \amp, 0.06, \decay, 0.09]);
add.value(0.13, \shSfxDieSpark, [\freq, 2637.02, \amp, 0.045, \decay, 0.085]);

Score(events)
)

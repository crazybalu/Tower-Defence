(
// 山海灵阵 — sfx_hero_down：神兽阵亡（约 0.6s，单声道 48kHz）
// 下行悲鸣（FM 下滑 + 颤音）→ 落地闷响 + 低沉丧钟 + 气化消散
var events, add, nid, master, fall, thump, bell, dissolve;

events = [];
nid = 1000;

master = SynthDef(\shSfxHeroDownMaster, { |bus=16, gain=2.2|
	var sig = In.ar(bus, 1);
	Out.ar(0, (sig * gain).tanh * 0.95);
});

// 下行悲鸣
fall = SynthDef(\shSfxHeroFall, { |out=16, amp=0.3, f0=460, f1=105, dur=0.44|
	var env, f, vibr, mod, sig;
	env = EnvGen.kr(Env.new([0, 1, 0.7, 0], [0.015, dur * 0.45, dur * 0.5], [2, -1, -3]), doneAction: 2);
	f = EnvGen.kr(Env([f0, f1], [dur * 0.8], [-2.5]));
	vibr = 1 + (0.02 * SinOsc.kr(7, 0) * EnvGen.kr(Env.linen(0.02, dur * 0.5, dur * 0.4)));
	mod = SinOsc.ar(f * 2.01, 0, f * 0.35 * EnvGen.kr(Env.perc(0.005, dur * 0.5, 1, -3)));
	sig = (SinOsc.ar((f * vibr) + mod, 0, 0.65) + (SinOsc.ar(f * 0.5, 0, 0.35))) * env;
	Out.ar(out, sig * amp);
});

// 落地闷响
thump = SynthDef(\shSfxHeroThump, { |out=16, amp=0.42, f0=98, f1=40, dur=0.25|
	var env, f, sig;
	env = EnvGen.kr(Env.perc(0.004, dur, 1, -3), doneAction: 2);
	f = EnvGen.kr(Env([f0, f1], [dur * 0.55], [-3]));
	sig = (SinOsc.ar(f, 0, 0.9) + (SinOsc.ar(f * 0.5, 0, 0.3))) * env;
	Out.ar(out, sig * amp);
});

// 低沉丧钟（FM）
bell = SynthDef(\shSfxHeroBell, { |out=16, freq=164.81, amp=0.09, decay=0.45, ratio=1.41, index=1.5|
	var env, mod, sig;
	env = EnvGen.kr(Env.perc(0.004, decay, 1, -4), doneAction: 2);
	mod = SinOsc.ar(freq * ratio, 0, freq * index * EnvGen.kr(Env.perc(0.002, decay * 0.25, 1, -3)));
	sig = (SinOsc.ar(freq + mod, 0, 0.85) + (SinOsc.ar(freq * 2.01, 0, 0.2) * EnvGen.kr(Env.perc(0.004, decay * 0.45, 1, -4)))) * env;
	Out.ar(out, sig * amp);
});

// 气化消散
dissolve = SynthDef(\shSfxHeroDissolve, { |out=16, amp=0.1, dur=0.4|
	var env, sweep, sig;
	env = EnvGen.kr(Env.perc(0.02, dur, 1, -3), doneAction: 2);
	sweep = EnvGen.kr(Env([2400, 380], [dur * 0.85], [-2]));
	sig = BPF.ar(WhiteNoise.ar(1), sweep, 1.2) * 1.8 * env;
	Out.ar(out, sig * amp);
});

[master, fall, thump, bell, dissolve].do { |d| events = events.add([0, [\d_recv, d.asBytes]]); };
events = events.add([0.0005, [\s_new, \shSfxHeroDownMaster, 9999, 0, 0, \bus, 16, \gain, 2.2]]);

add = { |t, dn, args|
	nid = nid + 1;
	events = events.add([t, [\s_new, dn, nid, 0, 0] ++ args]);
};

add.value(0.004, \shSfxHeroFall, [\amp, 0.3, \f0, 460, \f1, 105, \dur, 0.44]);
add.value(0.01, \shSfxHeroBell, [\freq, 164.81, \amp, 0.09, \decay, 0.44, \ratio, 1.41, \index, 1.5]);
add.value(0.015, \shSfxHeroDissolve, [\amp, 0.1, \dur, 0.4]);
add.value(0.26, \shSfxHeroThump, [\amp, 0.42, \f0, 98, \f1, 40, \dur, 0.25]);
// 低沉收尾轻钟
add.value(0.3, \shSfxHeroBell, [\freq, 123.47, \amp, 0.075, \decay, 0.26, \ratio, 1.41, \index, 1.2]);

Score(events)
)

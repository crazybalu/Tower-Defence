(
// 山海灵阵 — sfx_counter：五行克制命中（清脆强化，约 0.25s，单声道 48kHz）
// 命中闷点 + 明亮双钟磬（A6/E7）+ 高频灵光上扫，明确“克制生效”的正反馈
var events, add, nid, master, chime, shing, thud;

events = [];
nid = 1000;

master = SynthDef(\shSfxCounterMaster, { |bus=16, gain=2.0|
	var sig = In.ar(bus, 1);
	Out.ar(0, (sig * gain).tanh * 0.95);
});

// 明亮钟磬（FM）
chime = SynthDef(\shSfxCounterChime, { |out=16, freq=1760, amp=0.2, decay=0.19, ratio=3.01, index=1.1|
	var env, mod, sig;
	env = EnvGen.kr(Env.perc(0.0015, decay, 1, -5), doneAction: 2);
	mod = SinOsc.ar(freq * ratio, 0, freq * index * EnvGen.kr(Env.perc(0.001, decay * 0.32, 1, -4)));
	sig = SinOsc.ar(freq + mod, 0, 0.85)
		+ (SinOsc.ar(freq * 2.0, 0, 0.22) * EnvGen.kr(Env.perc(0.002, decay * 0.5, 1, -5)));
	sig = sig * env;
	Out.ar(out, sig * amp);
});

// 高频灵光上扫（正弦 + 噪声闪亮）
shing = SynthDef(\shSfxCounterShing, { |out=16, amp=0.13, dur=0.1|
	var env, f, sweep, sig;
	env = EnvGen.kr(Env.perc(0.002, dur, 1, -3), doneAction: 2);
	f = EnvGen.kr(Env([1500, 4200], [dur * 0.6], [3]));
	sweep = EnvGen.kr(Env([3500, 8000], [dur * 0.7], [2]));
	sig = (SinOsc.ar(f, 0, 0.45) + (BPF.ar(WhiteNoise.ar(1), sweep, 1.4) * 1.8)) * env;
	Out.ar(out, sig * amp);
});

// 克制命中的低频确认点
thud = SynthDef(\shSfxCounterThud, { |out=16, amp=0.3, f0=175, f1=68, dur=0.085|
	var env, f, sig;
	env = EnvGen.kr(Env.perc(0.003, dur, 1, -4), doneAction: 2);
	f = EnvGen.kr(Env([f0, f1], [dur * 0.6], [-2]));
	sig = SinOsc.ar(f, 0, 1) * env;
	Out.ar(out, sig * amp);
});

[master, chime, shing, thud].do { |d| events = events.add([0, [\d_recv, d.asBytes]]); };
events = events.add([0.0005, [\s_new, \shSfxCounterMaster, 9999, 0, 0, \bus, 16, \gain, 2.0]]);

add = { |t, dn, args|
	nid = nid + 1;
	events = events.add([t, [\s_new, dn, nid, 0, 0] ++ args]);
};

add.value(0.004, \shSfxCounterThud, [\amp, 0.3, \f0, 175, \f1, 68, \dur, 0.085]);
add.value(0.004, \shSfxCounterChime, [\freq, 1760.0, \amp, 0.22, \decay, 0.19, \ratio, 3.01, \index, 1.1]);
add.value(0.022, \shSfxCounterChime, [\freq, 2637.02, \amp, 0.15, \decay, 0.17, \ratio, 2.76, \index, 0.9]);
add.value(0.004, \shSfxCounterShing, [\amp, 0.13, \dur, 0.1]);
add.value(0.058, \shSfxCounterChime, [\freq, 3520.0, \amp, 0.085, \decay, 0.12, \ratio, 2.4, \index, 0.7]);

Score(events)
)

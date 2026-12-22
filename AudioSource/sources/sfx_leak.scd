(
// 山海灵阵 — sfx_leak：漏怪警报（低沉钟声，约 0.5s，单声道 48kHz）
// 两击低沉的警钟（A2 → G2）带非谐泛音与敲击噪声，低音下潜支撑
var events, add, nid, master, bell, sub;

events = [];
nid = 1000;

master = SynthDef(\shSfxLeakMaster, { |bus=16, gain=2.35|
	var sig = In.ar(bus, 1);
	Out.ar(0, (sig * gain).tanh * 0.95);
});

// 低沉警钟（加法非谐泛音）
bell = SynthDef(\shSfxLeakBell, { |out=16, freq=110, amp=0.34, dur=0.38|
	var ratios, sig, strike;
	ratios = [1, 2.0, 2.76, 4.07, 5.4];
	sig = Mix.new(Array.fill(5, { |k|
		var f, a, d;
		f = freq * ratios[k];
		a = 1 / (1 + (k * 0.7));
		d = dur / (1 + (k * 0.25));
		SinOsc.ar(f, 0, a) * EnvGen.kr(Env.perc(0.004 + (k * 0.002), d, 1, -4))
	}));
	strike = BPF.ar(WhiteNoise.ar(1), freq * 6, 1.5) * EnvGen.kr(Env.perc(0.002, 0.03));
	sig = (sig * 0.36) + (strike * 0.5);
	Out.ar(out, sig * amp);
});

// 低音下沉（钟槌重击感）
sub = SynthDef(\shSfxLeakSub, { |out=16, amp=0.3, f0=112, f1=60, dur=0.24|
	var env, f, sig;
	env = EnvGen.kr(Env.perc(0.004, dur, 1, -3), doneAction: 2);
	f = EnvGen.kr(Env([f0, f1], [dur * 0.6], [-2]));
	sig = SinOsc.ar(f, 0, 1) * env;
	Out.ar(out, sig * amp);
});

[master, bell, sub].do { |d| events = events.add([0, [\d_recv, d.asBytes]]); };
events = events.add([0.0005, [\s_new, \shSfxLeakMaster, 9999, 0, 0, \bus, 16, \gain, 2.35]]);

add = { |t, dn, args|
	nid = nid + 1;
	events = events.add([t, [\s_new, dn, nid, 0, 0] ++ args]);
};

// 第一击：A2；第二击：G2（下行警示）
add.value(0.004, \shSfxLeakBell, [\freq, 110.0, \amp, 0.34, \dur, 0.37]);
add.value(0.004, \shSfxLeakSub, [\amp, 0.3, \f0, 112, \f1, 60, \dur, 0.24]);
add.value(0.155, \shSfxLeakBell, [\freq, 98.0, \amp, 0.3, \dur, 0.32]);
add.value(0.155, \shSfxLeakSub, [\amp, 0.24, \f0, 100, \f1, 54, \dur, 0.22]);

Score(events)
)

(
// 山海灵阵 — sfx_click：界面点击（约 0.08s，单声道 48kHz）
// 清脆陶瓷/木鱼轻点：高频短正弦 + 低八度木腔 + 细噪声点
var events, add, nid, master, click;

events = [];
nid = 1000;

master = SynthDef(\shSfxClickMaster, { |bus=16, gain=1.6|
	var sig = In.ar(bus, 1);
	Out.ar(0, (sig * gain).tanh * 0.95);
});

click = SynthDef(\shSfxClick, { |out=16, amp=0.36, f=1750|
	var env1, env2, env3, tick, sig;
	env1 = EnvGen.kr(Env.perc(0.0006, 0.011, 1, -4), doneAction: 2);
	env2 = EnvGen.kr(Env.perc(0.0008, 0.022, 1, -4));
	env3 = EnvGen.kr(Env.perc(0.0004, 0.004, 1, -4));
	tick = BPF.ar(WhiteNoise.ar(1), 3600, 1.4) * 1.6;
	sig = (SinOsc.ar(f, 0, 0.8) * env1)
		+ (SinOsc.ar(f * 0.52, 0, 0.5) * env2)
		+ (tick * env3);
	Out.ar(out, sig * amp);
});

[master, click].do { |d| events = events.add([0, [\d_recv, d.asBytes]]); };
events = events.add([0.0005, [\s_new, \shSfxClickMaster, 9999, 0, 0, \bus, 16, \gain, 1.6]]);

add = { |t, dn, args|
	nid = nid + 1;
	events = events.add([t, [\s_new, dn, nid, 0, 0] ++ args]);
};

add.value(0.004, \shSfxClick, [\amp, 0.36, \f, 1750]);

Score(events)
)

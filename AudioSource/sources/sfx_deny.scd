(
// 山海灵阵 — sfx_deny：灵力不足/不可操作提示（短促下行双音，约 0.2s，单声道 48kHz）
// 木鱼/陶埙质感的短促“噗-噗”下行小二度，不刺耳
var events, add, nid, master, blip, tick;

events = [];
nid = 1000;

master = SynthDef(\shSfxDenyMaster, { |bus=16, gain=4.0|
	var sig = In.ar(bus, 1);
	Out.ar(0, (sig * gain).tanh * 0.95);
});

// 低通短音（方波 + 正弦，快速衰减）
blip = SynthDef(\shSfxDenyBlip, { |out=16, freq=196, amp=0.34, dur=0.07, cutoff=850|
	var env, osc, sig;
	env = EnvGen.kr(Env.perc(0.003, dur, 1, -4), doneAction: 2);
	osc = (Saw.ar(freq, 0.5) + Pulse.ar(freq, 0.42, 0.3) + SinOsc.ar(freq * 0.5, 0, 0.45));
	osc = LPF.ar(osc, cutoff) * (1 + (0.5 * EnvGen.kr(Env.perc(0.001, 0.02))));
	sig = osc * env;
	Out.ar(out, sig * amp);
});

// 轻微木质敲击点
tick = SynthDef(\shSfxDenyTick, { |out=16, amp=0.12, freq=2400|
	var env, sig;
	env = EnvGen.kr(Env.perc(0.0008, 0.008, 1, -4), doneAction: 2);
	sig = BPF.ar(WhiteNoise.ar(1), freq, 2.0) * env;
	Out.ar(out, sig * amp);
});

[master, blip, tick].do { |d| events = events.add([0, [\d_recv, d.asBytes]]); };
events = events.add([0.0005, [\s_new, \shSfxDenyMaster, 9999, 0, 0, \bus, 16, \gain, 4.0]]);

add = { |t, dn, args|
	nid = nid + 1;
	events = events.add([t, [\s_new, dn, nid, 0, 0] ++ args]);
};

// 第一声：G3；第二声：E3（下行小三度，明确“不可”语义）
add.value(0.004, \shSfxDenyBlip, [\freq, 196.0, \amp, 0.34, \dur, 0.07, \cutoff, 850]);
add.value(0.072, \shSfxDenyBlip, [\freq, 155.56, \amp, 0.32, \dur, 0.085, \cutoff, 760]);
add.value(0.004, \shSfxDenyTick, [\amp, 0.11, \freq, 2400]);
add.value(0.072, \shSfxDenyTick, [\amp, 0.09, \freq, 1900]);

Score(events)
)

(
// 山海灵阵 — sfx_select：选中阵眼或灵兽（约 0.15s，单声道 48kHz）
// 柔和上行双音钟磬（A5 → E6）+ 轻木质底音 + 细气声
var events, add, nid, master, chime, air;

events = [];
nid = 1000;

master = SynthDef(\shSfxSelectMaster, { |bus=16, gain=6.4|
	var sig = In.ar(bus, 1);
	Out.ar(0, (sig * gain).tanh * 0.95);
});

// 柔和钟磬
chime = SynthDef(\shSfxSelectChime, { |out=16, freq=880, amp=0.17, decay=0.075, ratio=2.76, index=0.85|
	var env, mod, sig;
	env = EnvGen.kr(Env.perc(0.002, decay, 1, -4), doneAction: 2);
	mod = SinOsc.ar(freq * ratio, 0, freq * index * EnvGen.kr(Env.perc(0.001, decay * 0.4, 1, -4)));
	sig = SinOsc.ar(freq + mod, 0, 0.85) + (SinOsc.ar(freq * 2, 0, 0.2));
	sig = sig * env;
	Out.ar(out, sig * amp);
});

// 细气声
air = SynthDef(\shSfxSelectAir, { |out=16, amp=0.05, dur=0.05|
	var env, sig;
	env = EnvGen.kr(Env.perc(0.002, dur, 1, -4), doneAction: 2);
	sig = BPF.ar(WhiteNoise.ar(1), 4200, 1.6) * 1.8 * env;
	Out.ar(out, sig * amp);
});

[master, chime, air].do { |d| events = events.add([0, [\d_recv, d.asBytes]]); };
events = events.add([0.0005, [\s_new, \shSfxSelectMaster, 9999, 0, 0, \bus, 16, \gain, 6.4]]);

add = { |t, dn, args|
	nid = nid + 1;
	events = events.add([t, [\s_new, dn, nid, 0, 0] ++ args]);
};

// 第一音 A5 + 木质底音
add.value(0.004, \shSfxSelectChime, [\freq, 880.0, \amp, 0.17, \decay, 0.07, \ratio, 2.76, \index, 0.85]);
add.value(0.004, \shSfxSelectChime, [\freq, 440.0, \amp, 0.11, \decay, 0.05, \ratio, 2.0, \index, 0.6]);
// 第二音 E6（上行纯五度，轻快确认）
add.value(0.048, \shSfxSelectChime, [\freq, 1318.51, \amp, 0.16, \decay, 0.085, \ratio, 2.0, \index, 1.0]);
add.value(0.004, \shSfxSelectAir, [\amp, 0.05, \dur, 0.05]);

Score(events)
)

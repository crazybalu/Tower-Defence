(
// 山海灵阵 — sfx_hero_respawn：神兽重生（约 0.6s，单声道 48kHz）
// 上升灵光正弦 + 上升气声 + D 大调神性铺底绽放 + 上行钟磬光点
var events, add, nid, master, rise, pad, chime, air;

events = [];
nid = 1000;

master = SynthDef(\shSfxHeroRespawnMaster, { |bus=16, gain=1.9|
	var sig = In.ar(bus, 1);
	Out.ar(0, (sig * gain).tanh * 0.95);
});

// 上升灵光（220 → 880Hz 上滑 + 二次谐波）
rise = SynthDef(\shSfxResRise, { |out=16, amp=0.16, f0=220, f1=880, dur=0.3|
	var env, f, sig;
	env = EnvGen.kr(Env.linen(0.03, dur * 0.53, dur * 0.4, 1, -2), doneAction: 2);
	f = EnvGen.kr(Env([f0, f1], [dur * 0.86], [3]));
	sig = (SinOsc.ar(f, 0, 0.8) + (SinOsc.ar(f * 2.0, 0, 0.22))) * env;
	Out.ar(out, sig * amp);
});

// 重生铺底（D 大调明亮和弦，快速绽放后收束）
pad = SynthDef(\shSfxResPad, { |out=16, freq=293.66, amp=0.135, cutoff=3000, vib=5.6|
	var env, lfo, f, osc, sig;
	env = EnvGen.kr(Env.new([0, 1, 0.6, 0], [0.035, 0.1, 0.33], [2, 0, -3]), doneAction: 2);
	lfo = 1 + (0.006 * EnvGen.kr(Env.linen(0.05, 0.2, 0.2)) * SinOsc.kr(vib, 0));
	f = freq * lfo;
	osc = Saw.ar(f * 0.996, 0.4) + Saw.ar(f * 1.004, 0.4) + SinOsc.ar(f, 0, 0.4) + SinOsc.ar(f * 2, 0, 0.12);
	sig = LPF.ar(osc, cutoff) * env;
	Out.ar(out, sig * amp);
});

// 上行钟磬光点
chime = SynthDef(\shSfxResChime, { |out=16, freq=880, amp=0.08, decay=0.22|
	var env, mod, sig;
	env = EnvGen.kr(Env.perc(0.002, decay, 1, -5), doneAction: 2);
	mod = SinOsc.ar(freq * 2.0, 0, freq * 0.9 * EnvGen.kr(Env.perc(0.001, decay * 0.3, 1, -4)));
	sig = (SinOsc.ar(freq + mod, 0, 0.85) + (SinOsc.ar(freq * 2, 0, 0.22))) * env;
	Out.ar(out, sig * amp);
});

// 上升气声
air = SynthDef(\shSfxResAir, { |out=16, amp=0.095, dur=0.34|
	var env, sweep, sig;
	env = EnvGen.kr(Env.linen(0.08, dur * 0.3, dur * 0.47, 1, -2), doneAction: 2);
	sweep = EnvGen.kr(Env([1500, 7000], [dur * 0.9], [2]));
	sig = BPF.ar(WhiteNoise.ar(1), sweep, 1.8) * 1.8 * env;
	Out.ar(out, sig * amp);
});

[master, rise, pad, chime, air].do { |d| events = events.add([0, [\d_recv, d.asBytes]]); };
events = events.add([0.0005, [\s_new, \shSfxHeroRespawnMaster, 9999, 0, 0, \bus, 16, \gain, 1.9]]);

add = { |t, dn, args|
	nid = nid + 1;
	events = events.add([t, [\s_new, dn, nid, 0, 0] ++ args]);
};

// 上升灵光与气声
add.value(0.004, \shSfxResRise, [\amp, 0.16, \f0, 220, \f1, 880, \dur, 0.3]);
add.value(0.004, \shSfxResAir, [\amp, 0.095, \dur, 0.34]);

// 0.10s 和弦绽放（D4 A4 D5 F#5 A5 + D6）
[293.66, 440.0, 587.33, 739.99, 880.0].do { |f|
	add.value(0.1, \shSfxResPad, [\freq, f, \amp, 0.135, \cutoff, 3000, \vib, 5.6]);
};
add.value(0.1, \shSfxResPad, [\freq, 1174.66, \amp, 0.06, \cutoff, 4200, \vib, 6.0]);
// 低声部确认（D3）
add.value(0.1, \shSfxResChime, [\freq, 146.83, \amp, 0.17, \decay, 0.18]);

// 上行钟磬光点（A5 → E6 → A6 → D7）
add.value(0.12, \shSfxResChime, [\freq, 880.0, \amp, 0.075, \decay, 0.2]);
add.value(0.18, \shSfxResChime, [\freq, 1318.51, \amp, 0.09, \decay, 0.22]);
add.value(0.24, \shSfxResChime, [\freq, 1760.0, \amp, 0.085, \decay, 0.22]);
add.value(0.3, \shSfxResChime, [\freq, 2349.32, \amp, 0.07, \decay, 0.2]);

Score(events)
)

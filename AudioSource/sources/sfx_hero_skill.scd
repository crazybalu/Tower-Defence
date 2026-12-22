(
// 山海灵阵 — sfx_hero_skill：神兽技能爆发（约 0.8s，单声道 48kHz）
// 蓄力上升（0~0.13s）→ 爆发：重击 + 大钟 + 明亮和弦 + 高频灵光 + 冲击气浪
var events, add, nid, master, riser, impact, gong, pad, chime, shock;

events = [];
nid = 1000;

master = SynthDef(\shSfxSkillMaster, { |bus=16, gain=1.62|
	var sig = In.ar(bus, 1);
	Out.ar(0, (sig * gain).tanh * 0.95);
});

// 蓄力上升
riser = SynthDef(\shSfxSkillRiser, { |out=16, amp=0.2, dur=0.13|
	var env, sweep, f, sig;
	env = EnvGen.kr(Env.linen(dur * 0.15, dur * 0.2, dur * 0.65, 1, 3), doneAction: 2);
	sweep = EnvGen.kr(Env([350, 5200], [dur * 0.95], [4]));
	f = EnvGen.kr(Env([220, 1400], [dur * 0.9], [3]));
	sig = ((BPF.ar(WhiteNoise.ar(1), sweep, 2.0) * 2.2 * 0.55) + (SinOsc.ar(f, 0, 0.4))) * env;
	Out.ar(out, sig * amp);
});

// 爆发重击（低音急坠）
impact = SynthDef(\shSfxSkillImpact, { |out=16, amp=0.48, f0=140, f1=38, dur=0.35|
	var env, f, sig;
	env = EnvGen.kr(Env.perc(0.004, dur, 1, -3), doneAction: 2);
	f = EnvGen.kr(Env([f0, f1], [dur * 0.55], [-3]));
	sig = (SinOsc.ar(f, 0, 0.9) + (SinOsc.ar(f * 0.5, 0, 0.3))) * env;
	Out.ar(out, sig * amp);
});

// 爆发大钟（明亮非谐泛音）
gong = SynthDef(\shSfxSkillGong, { |out=16, freq=146.83, amp=0.25, dur=0.62|
	var ratios, sig, air;
	ratios = [1, 1.5, 2.0, 2.67, 3.33, 4.16, 5.2, 6.4];
	sig = Mix.new(Array.fill(8, { |k|
		var f, a, d;
		f = freq * ratios[k];
		a = 1 / (1 + (k * 0.7));
		d = dur * (1 - (k * 0.075));
		SinOsc.ar(f, 0, a) * EnvGen.kr(Env.perc(0.004 + (k * 0.003), d, 1, -4))
	}));
	air = BPF.ar(WhiteNoise.ar(1), freq * 14, 1.0) * EnvGen.kr(Env.perc(0.003, 0.26, 1, -5));
	sig = (sig * 0.34) + (air * 0.55);
	Out.ar(out, sig * amp);
});

// 神性和弦（失谐锯齿 + 正弦，快速绽放后收束）
pad = SynthDef(\shSfxSkillPad, { |out=16, freq=293.66, amp=0.135, cutoff=3000, vib=6.0|
	var env, lfo, f, osc, sig;
	env = EnvGen.kr(Env.new([0, 1, 0.55, 0], [0.03, 0.1, 0.45], [2, 0, -3]), doneAction: 2);
	lfo = 1 + (0.006 * EnvGen.kr(Env.linen(0.05, 0.2, 0.2)) * SinOsc.kr(vib, 0));
	f = freq * lfo;
	osc = Saw.ar(f * 0.996, 0.4) + Saw.ar(f * 1.004, 0.4) + SinOsc.ar(f, 0, 0.4) + SinOsc.ar(f * 2, 0, 0.12);
	sig = LPF.ar(osc, cutoff) * env;
	Out.ar(out, sig * amp);
});

// 高频灵光点
chime = SynthDef(\shSfxSkillChime, { |out=16, freq=1318.51, amp=0.09, decay=0.25|
	var env, mod, sig;
	env = EnvGen.kr(Env.perc(0.002, decay, 1, -5), doneAction: 2);
	mod = SinOsc.ar(freq * 2.0, 0, freq * 1.0 * EnvGen.kr(Env.perc(0.001, decay * 0.3, 1, -4)));
	sig = (SinOsc.ar(freq + mod, 0, 0.85) + (SinOsc.ar(freq * 2, 0, 0.22))) * env;
	Out.ar(out, sig * amp);
});

// 冲击气浪
shock = SynthDef(\shSfxSkillShock, { |out=16, amp=0.16, dur=0.3|
	var env, sweep, sig;
	env = EnvGen.kr(Env.perc(0.012, dur, 1, -3), doneAction: 2);
	sweep = EnvGen.kr(Env([2400, 450], [dur * 0.8], [-2]));
	sig = BPF.ar(WhiteNoise.ar(1), sweep, 1.1) * 1.8 * env;
	Out.ar(out, sig * amp);
});

[master, riser, impact, gong, pad, chime, shock].do { |d| events = events.add([0, [\d_recv, d.asBytes]]); };
events = events.add([0.0005, [\s_new, \shSfxSkillMaster, 9999, 0, 0, \bus, 16, \gain, 1.62]]);

add = { |t, dn, args|
	nid = nid + 1;
	events = events.add([t, [\s_new, dn, nid, 0, 0] ++ args]);
};

// 蓄力
add.value(0.004, \shSfxSkillRiser, [\amp, 0.2, \dur, 0.13]);

// 0.125s 爆发：重击 + 大钟 + 冲击气浪
add.value(0.125, \shSfxSkillImpact, [\amp, 0.48, \f0, 140, \f1, 38, \dur, 0.35]);
add.value(0.125, \shSfxSkillGong, [\freq, 146.83, \amp, 0.25, \dur, 0.62]);
add.value(0.13, \shSfxSkillShock, [\amp, 0.16, \dur, 0.3]);

// D 大调神性和弦绽放（D4 A4 D5 F#5 A5 + D6）
[293.66, 440.0, 587.33, 739.99, 880.0].do { |f|
	add.value(0.125, \shSfxSkillPad, [\freq, f, \amp, 0.135, \cutoff, 3000, \vib, 6.0]);
};
add.value(0.125, \shSfxSkillPad, [\freq, 1174.66, \amp, 0.065, \cutoff, 4200, \vib, 6.5]);

// 高频灵光四散
[0.17, 0.23, 0.29, 0.36, 0.44, 0.52].do { |t, i|
	var freqs = [1318.51, 1760.0, 2093.0, 2637.02, 3135.96, 3520.0];
	var dec = 0.26 - (i * 0.02);
	var a = 0.1 - (i * 0.008);
	add.value(t, \shSfxSkillChime, [\freq, freqs[i], \amp, a, \decay, dec]);
};

Score(events)
)

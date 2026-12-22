(
// 山海灵阵 — sfx_build：建造落位（清脆灵光，约 0.4s，单声道 48kHz）
// 轻沉落位声 + 双音钟磬 + 上散灵光 + 气声闪亮
var events, add, nid, master, thump, chime, air;

events = [];
nid = 1000;

master = SynthDef(\shSfxBuildMaster, { |bus=16, gain=1.9|
	var sig = In.ar(bus, 1);
	Out.ar(0, (sig * gain).tanh * 0.95);
});

// 落位轻沉声（正弦下滑）
thump = SynthDef(\shSfxBuildThump, { |out=16, amp=0.32|
	var env, f, sig;
	env = EnvGen.kr(Env.perc(0.004, 0.13, 1, -4), doneAction: 2);
	f = 170 * (1 + (0.7 * EnvGen.kr(Env([0, 1, 0], [0.005, 0.08], [-6, -4]))));
	sig = SinOsc.ar(f, 0, 1) * env;
	Out.ar(out, sig * amp);
});

// 清脆灵光钟磬（FM + 八度泛音）
chime = SynthDef(\shSfxBuildChime, { |out=16, freq=1318.51, amp=0.2, decay=0.24, ratio=2.0, index=1.3|
	var env, mod, sig;
	env = EnvGen.kr(Env.perc(0.002, decay, 1, -5), doneAction: 2);
	mod = SinOsc.ar(freq * ratio, 0, freq * index * EnvGen.kr(Env.perc(0.001, decay * 0.35, 1, -4)));
	sig = SinOsc.ar(freq + mod, 0, 0.85)
		+ (SinOsc.ar(freq * 2.0, 0, 0.25) * EnvGen.kr(Env.perc(0.002, decay * 0.5, 1, -5)));
	sig = sig * env;
	Out.ar(out, sig * amp);
});

// 气声闪亮
air = SynthDef(\shSfxBuildAir, { |out=16, amp=0.1, dur=0.16|
	var env, sweep, sig;
	env = EnvGen.kr(Env.perc(0.004, dur, 1, -4), doneAction: 2);
	sweep = EnvGen.kr(Env([3200, 7500], [dur * 0.9], [2]));
	sig = HPF.ar(BPF.ar(WhiteNoise.ar(1), sweep, 1.2) * 2.2, 2500) * env;
	Out.ar(out, sig * amp);
});

[master, thump, chime, air].do { |d| events = events.add([0, [\d_recv, d.asBytes]]); };
events = events.add([0.0005, [\s_new, \shSfxBuildMaster, 9999, 0, 0, \bus, 16, \gain, 1.9]]);

add = { |t, dn, args|
	nid = nid + 1;
	events = events.add([t, [\s_new, dn, nid, 0, 0] ++ args]);
};

// 落位轻沉 + 主双音（E6 + B6）
add.value(0.004, \shSfxBuildThump, [\amp, 0.32]);
add.value(0.006, \shSfxBuildChime, [\freq, 1318.51, \amp, 0.2, \decay, 0.24, \ratio, 2.0, \index, 1.3]);
add.value(0.012, \shSfxBuildChime, [\freq, 1975.53, \amp, 0.13, \decay, 0.2, \ratio, 2.0, \index, 1.1]);
// 上散灵光（五连高频光点）
[0.05, 0.09, 0.13, 0.17, 0.21].do { |t, i|
	var freqs = [2637.02, 3135.96, 3520.0, 3951.07, 4698.64];
	var a = 0.078 - (i * 0.006);
	var dec = 0.15 - (i * 0.012);
	add.value(t, \shSfxBuildChime, [\freq, freqs[i], \amp, a, \decay, dec, \ratio, 2.4, \index, 0.8]);
};
add.value(0.008, \shSfxBuildAir, [\amp, 0.1, \dur, 0.16]);

Score(events)
)

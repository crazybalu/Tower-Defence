(
// 山海灵阵 — sfx_wave_start：波次开始号角（约 0.8s，单声道 48kHz）
// 号角上行五度呼唤（D3 → A3，叠 D4），铜管式锯齿低通 + 战鼓两击 + 轻钟磬点缀
var events, add, nid, master, horn, drum, chime;

events = [];
nid = 1000;

master = SynthDef(\shSfxWaveMaster, { |bus=16, gain=1.9|
	var sig = In.ar(bus, 1);
	Out.ar(0, (sig * gain).tanh * 0.95);
});

// 号角（双锯齿 + 脉冲 + 低八度，低通包络 + 轻颤音）
horn = SynthDef(\shSfxWaveHorn, { |out=16, freq=146.83, amp=0.24, dur=0.3, cut=1700, atk=0.05, rel=0.3, vib=5.2|
	var env, f, cutEnv, osc, sig;
	env = EnvGen.kr(Env.linen(atk, dur * (1 - atk - rel), dur * rel, 1, -2), doneAction: 2);
	f = freq * (1 + (0.006 * EnvGen.kr(Env.linen(atk, dur * 0.4, dur * 0.5)) * SinOsc.kr(vib, 0)));
	cutEnv = cut * (0.55 + (0.45 * EnvGen.kr(Env.linen(atk, dur * 0.3, dur * 0.55))));
	osc = Saw.ar(f * 0.997, 0.45) + Saw.ar(f * 1.003, 0.45) + Pulse.ar(f, 0.38, 0.28) + SinOsc.ar(f * 0.5, 0, 0.3);
	sig = LPF.ar(osc, cutEnv) * env;
	Out.ar(out, sig * amp);
});

// 战鼓
drum = SynthDef(\shSfxWaveDrum, { |out=16, amp=0.36, freq=88|
	var env, body, skin, noise, sig;
	env = EnvGen.kr(Env.perc(0.004, 0.3, 1, -4), doneAction: 2);
	body = SinOsc.ar(freq * (1 + (1.0 * EnvGen.kr(Env([0, 1, 0], [0.006, 0.1], [-8, -5])))), 0, 1);
	skin = SinOsc.ar(freq * 1.52 * (1 + (0.4 * EnvGen.kr(Env([0, 1, 0], [0.004, 0.05])))), 0, 0.35);
	noise = BPF.ar(WhiteNoise.ar(0.8), 1400, 1.0) * EnvGen.kr(Env.perc(0.001, 0.026));
	sig = ((body + skin) * env) + (noise * 0.5);
	Out.ar(out, sig * amp);
});

// 号角上的钟磬亮音
chime = SynthDef(\shSfxWaveChime, { |out=16, freq=880, amp=0.055, decay=0.3|
	var env, mod, sig;
	env = EnvGen.kr(Env.perc(0.002, decay, 1, -5), doneAction: 2);
	mod = SinOsc.ar(freq * 2.0, 0, freq * 0.9 * EnvGen.kr(Env.perc(0.001, decay * 0.3, 1, -4)));
	sig = (SinOsc.ar(freq + mod, 0, 0.85) + (SinOsc.ar(freq * 2, 0, 0.2))) * env;
	Out.ar(out, sig * amp);
});

[master, horn, drum, chime].do { |d| events = events.add([0, [\d_recv, d.asBytes]]); };
events = events.add([0.0005, [\s_new, \shSfxWaveMaster, 9999, 0, 0, \bus, 16, \gain, 1.9]]);

add = { |t, dn, args|
	nid = nid + 1;
	events = events.add([t, [\s_new, dn, nid, 0, 0] ++ args]);
};

// 第一声：D3 + A3 短促起势
add.value(0.004, \shSfxWaveHorn, [\freq, 146.83, \amp, 0.24, \dur, 0.24, \cut, 1500, \atk, 0.045, \rel, 0.3]);
add.value(0.004, \shSfxWaveHorn, [\freq, 220.0, \amp, 0.14, \dur, 0.24, \cut, 1700, \atk, 0.045, \rel, 0.3]);
// 第二声：A3 + D4 + 低八度 A2 长音（上扬五度，开阔）
add.value(0.21, \shSfxWaveHorn, [\freq, 220.0, \amp, 0.24, \dur, 0.46, \cut, 1900, \atk, 0.05, \rel, 0.3]);
add.value(0.21, \shSfxWaveHorn, [\freq, 293.66, \amp, 0.13, \dur, 0.46, \cut, 2100, \atk, 0.06, \rel, 0.3]);
add.value(0.21, \shSfxWaveHorn, [\freq, 110.0, \amp, 0.16, \dur, 0.46, \cut, 1100, \atk, 0.05, \rel, 0.3]);
// 战鼓两击与亮音
add.value(0.004, \shSfxWaveDrum, [\amp, 0.3, \freq, 92]);
add.value(0.21, \shSfxWaveDrum, [\amp, 0.36, \freq, 86]);
add.value(0.21, \shSfxWaveChime, [\freq, 880.0, \amp, 0.05, \decay, 0.32]);

Score(events)
)

// VEILWARD — Ink & Lanterns Acoustic Physical-Modeling Synthesis Engine (v2 + Circular Seamless Loop Mode)
// Original C++17 DSP engine (standard library only, zero external assets/samples).
// Author: VEILWARD project (AUDIO.REWORK.1a #119 -> AUDIO.REWORK.1b #121)
// Deterministic 48 kHz 64-bit internal stereo renderer with:
//   - Extended Karplus-Strong plucked waveguides (koto, shamisen) + paulownia/skin body EQ
//   - Breathy bamboo shakuhachi/shinobue flute with organic micro-drift, chiff, air & vibrato
//   - Warm non-nasal solo bowed erhu/viola & silky 5-voice chamber string ensemble
//   - Grounded cello/contrabass (arco & marcato)
//   - Airy restrained twilight sho-inspired pad & sparse warm temple rin bell
//   - Physical modal ritual percussion (authoritative odaiko, crisp shime-daiko, rim ka, hyoshigi)
//   - Early reflections + 8-channel Hadamard FDN sanctuary hall reverb
//   - Mastering EQ (Combat SFX headroom curve), gentle glue compression, clean safety ceiling

#include <algorithm>
#include <array>
#include <cmath>
#include <cstdint>
#include <fstream>
#include <iomanip>
#include <iostream>
#include <map>
#include <sstream>
#include <string>
#include <vector>

namespace {

constexpr double kPi = 3.14159265358979323846;
constexpr double kTau = 2.0 * kPi;

struct Rng {
    uint64_t state;
    explicit Rng(uint64_t seed) : state(seed ? seed : 0x9e3779b97f4a7c15ULL) {}
    uint64_t next_u64() {
        uint64_t x = state;
        x ^= x >> 12;
        x ^= x << 25;
        x ^= x >> 27;
        state = x;
        return x * 0x2545F4914F6CDD1DULL;
    }
    double uniform() {
        return (static_cast<double>(next_u64() >> 11) * (1.0 / 9007199254740992.0)) * 2.0 - 1.0;
    }
};

inline double midi_to_hz(double midi) {
    return 440.0 * std::pow(2.0, (midi - 69.0) / 12.0);
}

inline double smoothstep(double x) {
    x = std::clamp(x, 0.0, 1.0);
    return x * x * (3.0 - 2.0 * x);
}

struct Biquad {
    double b0 = 1.0, b1 = 0.0, b2 = 0.0, a1 = 0.0, a2 = 0.0;
    double z1 = 0.0, z2 = 0.0;

    void reset() { z1 = z2 = 0.0; }

    void set_lowpass(double fs, double fc, double q = 0.7071) {
        fc = std::clamp(fc, 20.0, fs * 0.45);
        double w0 = kTau * fc / fs;
        double cw = std::cos(w0);
        double sw = std::sin(w0);
        double alpha = sw / (2.0 * q);
        double a0 = 1.0 + alpha;
        b0 = ((1.0 - cw) * 0.5) / a0;
        b1 = (1.0 - cw) / a0;
        b2 = ((1.0 - cw) * 0.5) / a0;
        a1 = (-2.0 * cw) / a0;
        a2 = (1.0 - alpha) / a0;
    }

    void set_highpass(double fs, double fc, double q = 0.7071) {
        fc = std::clamp(fc, 10.0, fs * 0.45);
        double w0 = kTau * fc / fs;
        double cw = std::cos(w0);
        double sw = std::sin(w0);
        double alpha = sw / (2.0 * q);
        double a0 = 1.0 + alpha;
        b0 = ((1.0 + cw) * 0.5) / a0;
        b1 = -(1.0 + cw) / a0;
        b2 = ((1.0 + cw) * 0.5) / a0;
        a1 = (-2.0 * cw) / a0;
        a2 = (1.0 - alpha) / a0;
    }

    void set_bandpass(double fs, double fc, double q) {
        fc = std::clamp(fc, 20.0, fs * 0.45);
        double w0 = kTau * fc / fs;
        double cw = std::cos(w0);
        double sw = std::sin(w0);
        double alpha = sw / (2.0 * q);
        double a0 = 1.0 + alpha;
        b0 = alpha / a0;
        b1 = 0.0;
        b2 = -alpha / a0;
        a1 = (-2.0 * cw) / a0;
        a2 = (1.0 - alpha) / a0;
    }

    void set_peaking(double fs, double fc, double q, double gain_db) {
        fc = std::clamp(fc, 20.0, fs * 0.45);
        double a = std::pow(10.0, gain_db / 40.0);
        double w0 = kTau * fc / fs;
        double cw = std::cos(w0);
        double sw = std::sin(w0);
        double alpha = sw / (2.0 * q);
        double a0 = 1.0 + alpha / a;
        b0 = (1.0 + alpha * a) / a0;
        b1 = (-2.0 * cw) / a0;
        b2 = (1.0 - alpha * a) / a0;
        a1 = (-2.0 * cw) / a0;
        a2 = (1.0 - alpha / a) / a0;
    }

    void set_highshelf(double fs, double fc, double slope, double gain_db) {
        fc = std::clamp(fc, 20.0, fs * 0.45);
        double a = std::pow(10.0, gain_db / 40.0);
        double w0 = kTau * fc / fs;
        double cw = std::cos(w0);
        double sw = std::sin(w0);
        double alpha = sw * 0.5 * std::sqrt((a + 1.0 / a) * (1.0 / slope - 1.0) + 2.0);
        double two_sqrt_a_alpha = 2.0 * std::sqrt(a) * alpha;
        double a0 = (a + 1.0) - (a - 1.0) * cw + two_sqrt_a_alpha;
        b0 = (a * ((a + 1.0) + (a - 1.0) * cw + two_sqrt_a_alpha)) / a0;
        b1 = (-2.0 * a * ((a - 1.0) + (a + 1.0) * cw)) / a0;
        b2 = (a * ((a + 1.0) + (a - 1.0) * cw - two_sqrt_a_alpha)) / a0;
        a1 = (2.0 * ((a - 1.0) - (a + 1.0) * cw)) / a0;
        a2 = ((a + 1.0) - (a - 1.0) * cw - two_sqrt_a_alpha) / a0;
    }

    inline double process(double x) {
        double y = b0 * x + z1;
        z1 = b1 * x - a1 * y + z2;
        z2 = b2 * x - a2 * y;
        return y;
    }
};

struct NoteEvent {
    std::string inst;
    double start = 0.0;
    double dur = 1.0;
    double midi = 60.0;
    double vel = 0.7;
    double pan = 0.0;
    double reverb = 0.3;
    double bend = 0.0;
    double extra = 0.0;
};

struct StereoBuf {
    std::vector<double> l;
    std::vector<double> r;
    explicit StereoBuf(size_t n = 0) : l(n, 0.0), r(n, 0.0) {}
};

void add_mono_to_stereo(
    StereoBuf& dry,
    StereoBuf& wet_send,
    const std::vector<double>& mono,
    size_t start_sample,
    double gain,
    double pan,
    double reverb_send,
    bool wrap_loop
) {
    pan = std::clamp(pan, -1.0, 1.0);
    double angle = (pan + 1.0) * 0.25 * kPi;
    double gl = std::cos(angle) * gain;
    double gr = std::sin(angle) * gain;
    double rl = gl * reverb_send;
    double rr = gr * reverb_send;
    size_t n = mono.size();
    size_t limit = dry.l.size();
    if (limit == 0) return;
    for (size_t i = 0; i < n; ++i) {
        size_t idx = start_sample + i;
        if (wrap_loop) {
            idx %= limit;
        } else if (idx >= limit) {
            break;
        }
        double s = mono[i];
        dry.l[idx] += s * gl;
        dry.r[idx] += s * gr;
        wet_send.l[idx] += s * rl;
        wet_send.r[idx] += s * rr;
    }
}

// ---------------------------------------------------------------------------
// 1. Extended Karplus-Strong Plucked String (Koto & Shamisen)
// ---------------------------------------------------------------------------
std::vector<double> render_plucked(
    const NoteEvent& ev,
    double fs,
    bool is_shamisen,
    uint64_t seed
) {
    Rng rng(seed);
    double tail = is_shamisen ? 0.50 : 1.70;
    double total_sec = ev.dur + tail;
    size_t n = static_cast<size_t>(std::ceil(total_sec * fs));
    std::vector<double> out(n, 0.0);

    double f0 = midi_to_hz(ev.midi);
    double pick_pos = is_shamisen ? 0.14 : 0.22;
    const int n_strings = 2;
    const double detune_cents[2] = { is_shamisen ? -0.75 : -0.50, is_shamisen ? 0.75 : 0.50 };

    Biquad eq_body1, eq_body2, eq_dehonk, exc_lp, out_hp, out_lp;
    if (is_shamisen) {
        // Warm taut skin + wood resonance, tame boxy/marimba mid-honk
        eq_body1.set_peaking(fs, 210.0, 1.2, 3.5);
        eq_body2.set_peaking(fs, 1650.0, 1.3, 2.2);
        eq_dehonk.set_peaking(fs, 680.0, 1.4, -3.5);
        exc_lp.set_lowpass(fs, 2100.0 + ev.vel * 3800.0, 0.75);
        out_hp.set_highpass(fs, 90.0, 0.707);
        out_lp.set_lowpass(fs, 5400.0, 0.707);
    } else {
        // Paulownia wood koto body warmth
        eq_body1.set_peaking(fs, 195.0, 1.1, 3.2);
        eq_body2.set_peaking(fs, 920.0, 1.2, 1.8);
        eq_dehonk.set_peaking(fs, 520.0, 1.5, -1.5);
        exc_lp.set_lowpass(fs, 1350.0 + ev.vel * 2900.0, 0.75);
        out_hp.set_highpass(fs, 62.0, 0.707);
        out_lp.set_lowpass(fs, 5200.0, 0.707);
    }

    size_t max_delay = static_cast<size_t>(std::ceil(fs / std::max(30.0, f0 * 0.7))) + 16;

    std::array<std::vector<double>, n_strings> buf;
    std::array<size_t, n_strings> wpos{};
    std::array<double, n_strings> lp_state{};
    std::array<double, n_strings> ap_state{};
    std::array<double, n_strings> ap_prev_x{};

    size_t base_period = std::max<size_t>(16, static_cast<size_t>(std::round(fs / f0)));
    std::vector<double> exc(base_period, 0.0);
    double prev_n = 0.0;
    for (size_t i = 0; i < base_period; ++i) {
        double white = rng.uniform();
        prev_n = 0.60 * prev_n + 0.40 * white;
        double shape = std::sin(kPi * static_cast<double>(i) / static_cast<double>(base_period));
        double impulse = (i < 6) ? (is_shamisen ? 0.65 : 0.28) * (1.0 - static_cast<double>(i) / 6.0) : 0.0;
        exc[i] = exc_lp.process((prev_n * 0.85 + impulse) * (0.45 + 0.55 * shape));
    }
    double mean = 0.0;
    for (double v : exc) mean += v;
    mean /= static_cast<double>(exc.size());
    for (double& v : exc) v -= mean;

    size_t pick_delay = std::max<size_t>(1, static_cast<size_t>(std::round(base_period * pick_pos)));
    std::vector<double> combed(base_period, 0.0);
    for (size_t i = 0; i < base_period; ++i) {
        double delayed = (i >= pick_delay) ? exc[i - pick_delay] : 0.0;
        combed[i] = exc[i] - (is_shamisen ? 0.82 : 0.70) * delayed;
    }

    for (int s = 0; s < n_strings; ++s) {
        buf[s].assign(max_delay, 0.0);
        wpos[s] = 0;
        lp_state[s] = 0.0;
        ap_state[s] = 0.0;
        ap_prev_x[s] = 0.0;
        for (size_t i = 0; i < base_period && i < max_delay; ++i) {
            buf[s][i] = combed[i] * (s == 0 ? 1.0 : 0.84);
        }
        wpos[s] = base_period % max_delay;
    }

    double rt60 = is_shamisen
        ? std::clamp(0.95 * std::pow(220.0 / f0, 0.42), 0.30, 1.15)
        : std::clamp(3.6 * std::pow(260.0 / f0, 0.36), 1.35, 4.6);
    double loop_gain_base = std::pow(10.0, -3.0 / (rt60 * f0));
    double damp_coeff = is_shamisen ? (0.24 + 0.12 * (1.0 - ev.vel)) : (0.34 + 0.16 * (1.0 - ev.vel));

    Biquad snap_bp;
    snap_bp.set_bandpass(fs, 2250.0, 1.4);

    for (size_t i = 0; i < n; ++i) {
        double t = static_cast<double>(i) / fs;

        double tension_cents = (is_shamisen ? 12.0 : 5.0) * ev.vel * std::exp(-t * 36.0);
        double bend_semi = 0.0;
        if (std::abs(ev.bend) > 1e-4) {
            if (ev.extra > 0.5) {
                double b_t = std::clamp((t - 0.10) / 0.17, 0.0, 1.0);
                bend_semi = ev.bend * smoothstep(b_t);
            } else {
                double b_t = std::clamp(t / 0.095, 0.0, 1.0);
                bend_semi = ev.bend * (1.0 - smoothstep(b_t));
            }
        }

        double sample_sum = 0.0;
        for (int s = 0; s < n_strings; ++s) {
            double freq = f0 * std::pow(2.0, (bend_semi * 100.0 + detune_cents[s] + tension_cents) / 1200.0);
            double delay_samples = std::clamp(fs / freq - 0.5, 4.0, static_cast<double>(max_delay - 3));
            size_t int_d = static_cast<size_t>(std::floor(delay_samples));
            double frac = delay_samples - static_cast<double>(int_d);

            size_t r1 = (wpos[s] + max_delay - int_d) % max_delay;
            size_t r2 = (wpos[s] + max_delay - int_d - 1) % max_delay;
            double x = buf[s][r1] * (1.0 - frac) + buf[s][r2] * frac;

            double ap_c = is_shamisen ? 0.12 : 0.20;
            double ap_y = ap_c * x + ap_prev_x[s] - ap_c * ap_state[s];
            ap_prev_x[s] = x;
            ap_state[s] = ap_y;

            lp_state[s] = (1.0 - damp_coeff) * ap_y + damp_coeff * lp_state[s];

            double mute_mul = 1.0;
            if (t > ev.dur) {
                mute_mul = is_shamisen ? 0.990 : 0.9978;
            }
            double fb = lp_state[s] * loop_gain_base * mute_mul;
            buf[s][wpos[s]] = fb;
            wpos[s] = (wpos[s] + 1) % max_delay;
            sample_sum += fb;
        }

        double raw = sample_sum * 0.54;
        if (is_shamisen) {
            raw = std::tanh(raw * 1.45) * 0.82;
            if (t < 0.015) {
                double snap = snap_bp.process(rng.uniform()) * std::exp(-t * 250.0) * 0.26 * ev.vel;
                raw += snap;
            }
        }

        double y = eq_dehonk.process(eq_body2.process(eq_body1.process(raw)));
        y = out_lp.process(out_hp.process(y));

        double atk = std::min(1.0, t / 0.0016);
        double rel = std::min(1.0, (total_sec - t) / 0.045);
        out[i] = y * atk * rel * ev.vel * (is_shamisen ? 1.35 : 1.85);
    }
    return out;
}

// ---------------------------------------------------------------------------
// 2. Breathy Bamboo Flute (Shakuhachi / Shinobue) — Organic Breath & Drift
// ---------------------------------------------------------------------------
std::vector<double> render_flute(const NoteEvent& ev, double fs, uint64_t seed) {
    Rng rng(seed);
    bool energetic = (ev.extra > 0.5);
    double rel_sec = energetic ? 0.22 : 0.44;
    double total_sec = ev.dur + rel_sec;
    size_t n = static_cast<size_t>(std::ceil(total_sec * fs));
    std::vector<double> out(n, 0.0);

    double f0 = midi_to_hz(ev.midi);
    double phase = 0.0;
    double vib_phase = rng.uniform() * kPi;
    double drift_lp = 0.0;
    double amp_drift_lp = 0.0;

    Biquad chiff_bp, air_bp, air_bp2, wood_warm, out_hp, out_lp;
    chiff_bp.set_bandpass(fs, std::clamp(f0 * 1.85, 800.0, 2900.0), 1.9);
    air_bp.set_bandpass(fs, std::clamp(f0 * 1.0, 300.0, 2200.0), 2.8);
    air_bp2.set_bandpass(fs, std::clamp(f0 * 2.4, 1400.0, 3600.0), 1.8);
    wood_warm.set_peaking(fs, 880.0, 1.0, 2.5);
    out_hp.set_highpass(fs, 195.0, 0.707);
    out_lp.set_lowpass(fs, energetic ? 4600.0 : 3700.0, 0.72);

    double atk_time = energetic ? 0.062 : 0.145;
    double vib_delay = energetic ? 0.15 : 0.26;
    double vib_rate = energetic ? 5.35 : 4.65;
    double vib_depth_cents = energetic ? 16.0 : 14.0;
    double slide_time = energetic ? 0.070 : 0.130;

    for (size_t i = 0; i < n; ++i) {
        double t = static_cast<double>(i) / fs;

        double env = 1.0;
        if (t < atk_time) {
            env = smoothstep(t / atk_time);
        } else if (t > ev.dur) {
            double rt = (t - ev.dur) / rel_sec;
            env = std::pow(std::max(0.0, 1.0 - rt), 1.75);
        } else {
            double norm = (t - atk_time) / std::max(0.05, ev.dur - atk_time);
            env = 0.84 + 0.20 * std::sin(norm * kPi) - 0.14 * norm * norm;
        }

        // Slow organic human breath micro-drift (±3.5 cents, ±4% amplitude)
        double wn = rng.uniform();
        drift_lp += 0.00025 * (wn - drift_lp);
        amp_drift_lp += 0.00035 * (rng.uniform() - amp_drift_lp);
        double human_cents = drift_lp * 140.0;
        double human_amp = 1.0 + amp_drift_lp * 1.4;

        double vib_amt = smoothstep((t - vib_delay) / 0.28);
        vib_phase += kTau * vib_rate / fs;
        double vib = std::sin(vib_phase) * vib_amt;

        double bend_semi = 0.0;
        if (std::abs(ev.bend) > 1e-4) {
            bend_semi = ev.bend * (1.0 - smoothstep(t / slide_time));
        }

        double freq = f0 * std::pow(2.0, (bend_semi * 100.0 + vib * vib_depth_cents + human_cents) / 1200.0);
        phase += kTau * freq / fs;
        if (phase > kTau) phase -= kTau;

        // Bamboo flute harmonics (warmer fundamental + gentle 2nd/3rd, soft saturation)
        double bright = std::clamp(ev.vel * (0.65 + 0.45 * env), 0.15, 1.1);
        double h1 = std::sin(phase);
        double h2 = std::sin(2.0 * phase + 0.24) * (0.18 + 0.15 * bright);
        double h3 = std::sin(3.0 * phase - 0.14) * (0.045 + 0.055 * bright);
        double h4 = std::sin(4.0 * phase + 0.35) * (0.014 * bright);
        double tone = std::tanh((h1 + h2 + h3 + h4) * 1.08) * (1.0 + 0.06 * vib);

        // Rich breathy shakuhachi chiff & continuous velvety air stream
        double chiff_env = std::exp(-t / (energetic ? 0.036 : 0.060)) * smoothstep(t / 0.008);
        double chiff = chiff_bp.process(wn) * chiff_env * (energetic ? 0.62 : 0.56);
        double air_level = energetic ? 0.52 : 0.64;
        double air = (air_bp.process(wn) * 0.22 + air_bp2.process(wn) * 0.105) * env * air_level;

        double y = (tone * env * 0.68 + chiff * 0.42 + air * 0.54) * human_amp;
        y = out_lp.process(out_hp.process(wood_warm.process(y)));
        out[i] = y * ev.vel * 0.40;
    }
    return out;
}

// ---------------------------------------------------------------------------
// 3. Warm Singing Bowed String Lead (Erhu / Solo Viola-Violin, Non-Nasal)
// ---------------------------------------------------------------------------
std::vector<double> render_erhu(const NoteEvent& ev, double fs, uint64_t seed) {
    Rng rng(seed);
    bool combat_lead = (ev.extra > 0.5);
    double rel_sec = combat_lead ? 0.24 : 0.36;
    double total_sec = ev.dur + rel_sec;
    size_t n = static_cast<size_t>(std::ceil(total_sec * fs));
    std::vector<double> out(n, 0.0);

    double f0 = midi_to_hz(ev.midi);
    // 4-voice warm chamber solo/divisi bowed string (eliminates thin reedy buzz)
    constexpr int kV = 4;
    std::array<double, kV> phase{};
    const double detune_c[kV] = { -4.2, -1.3, 1.5, 4.4 };
    for (int v = 0; v < kV; ++v) phase[v] = rng.uniform() * kPi;
    double vib_phase = rng.uniform() * kPi;

    // Smooth wooden violin/erhu body shaping via gentle peaking EQ (NOT narrow high-Q bandpass!)
    Biquad wood_low, cut_nasal, sing_hi, rosin_bp, out_hp, out_lp;
    wood_low.set_peaking(fs, 340.0, 0.9, 3.8);
    cut_nasal.set_peaking(fs, 1250.0, 1.0, -3.8);
    sing_hi.set_peaking(fs, 2600.0, 1.1, 1.8);
    rosin_bp.set_bandpass(fs, 2200.0, 1.4);
    out_hp.set_highpass(fs, 160.0, 0.707);
    out_lp.set_lowpass(fs, combat_lead ? 4100.0 : 3500.0, 0.72);

    double atk_time = combat_lead ? 0.058 : 0.145;
    double vib_delay = combat_lead ? 0.13 : 0.22;

    for (size_t i = 0; i < n; ++i) {
        double t = static_cast<double>(i) / fs;

        double env = 1.0;
        if (t < atk_time) {
            env = smoothstep(t / atk_time);
        } else if (t > ev.dur) {
            double rt = (t - ev.dur) / rel_sec;
            env = std::pow(std::max(0.0, 1.0 - rt), 1.65);
        } else {
            double norm = (t - atk_time) / std::max(0.05, ev.dur - atk_time);
            env = 0.84 + 0.20 * std::sin(norm * kPi) - 0.08 * norm;
        }

        double vib_amt = smoothstep((t - vib_delay) / 0.22);
        vib_phase += kTau * 5.25 / fs;
        double vib = std::sin(vib_phase) * vib_amt;

        double bend_semi = 0.0;
        if (std::abs(ev.bend) > 1e-4) {
            bend_semi = ev.bend * (1.0 - smoothstep(t / 0.090));
        }

        double v_sum = 0.0;
        for (int v = 0; v < kV; ++v) {
            double freq = f0 * std::pow(2.0, (bend_semi * 100.0 + detune_c[v] + vib * 15.0) / 1200.0);
            phase[v] += kTau * freq / fs;
            if (phase[v] > kTau) phase[v] -= kTau;

            // Smooth warm bowed harmonic series (strong fundamental + mellow upper partials)
            double s = std::sin(phase[v])
                     + 0.46 * std::sin(2.0 * phase[v] + 0.1)
                     + 0.24 * std::sin(3.0 * phase[v] - 0.1)
                     + 0.13 * std::sin(4.0 * phase[v])
                     + 0.07 * std::sin(5.0 * phase[v])
                     + 0.035 * std::sin(6.0 * phase[v])
                     + 0.018 * std::sin(7.0 * phase[v]);
            v_sum += s * (0.25);
        }

        double rosin_env = std::exp(-t / 0.045) * smoothstep(t / 0.008);
        double rosin = rosin_bp.process(rng.uniform()) * rosin_env * 0.12;

        double y = sing_hi.process(cut_nasal.process(wood_low.process(v_sum))) * env + rosin;
        y = out_lp.process(out_hp.process(y)) * (1.0 + 0.05 * vib);
        out[i] = y * ev.vel * 0.34;
    }
    return out;
}

// ---------------------------------------------------------------------------
// 4. Silky Chamber Bowed String Ensemble (Restrained Velvet Cushion)
// ---------------------------------------------------------------------------
std::vector<double> render_strings(const NoteEvent& ev, double fs, uint64_t seed) {
    Rng rng(seed);
    double atk_time = (ev.extra > 0.5) ? 0.24 : 0.55;
    double rel_sec = (ev.extra > 0.5) ? 0.50 : 1.05;
    double total_sec = ev.dur + rel_sec;
    size_t n = static_cast<size_t>(std::ceil(total_sec * fs));
    std::vector<double> out(n, 0.0);

    double f0 = midi_to_hz(ev.midi);
    constexpr int kVoices = 5;
    std::array<double, kVoices> phase{};
    std::array<double, kVoices> lfo_phase{};
    std::array<double, kVoices> lfo_rate{};
    const double detune_c[kVoices] = { -8.5, -3.6, 0.0, 3.8, 8.8 };

    for (int v = 0; v < kVoices; ++v) {
        phase[v] = rng.uniform() * kPi;
        lfo_phase[v] = rng.uniform() * kPi;
        lfo_rate[v] = 0.38 + 0.13 * v;
    }

    Biquad cut_mud, out_hp, out_lp;
    cut_mud.set_peaking(fs, 360.0, 0.9, -2.5);
    out_hp.set_highpass(fs, 145.0, 0.707);
    out_lp.set_lowpass(fs, 2750.0, 0.707);

    for (size_t i = 0; i < n; ++i) {
        double t = static_cast<double>(i) / fs;

        double env = 1.0;
        if (t < atk_time) {
            env = smoothstep(t / atk_time);
        } else if (t > ev.dur) {
            double rt = (t - ev.dur) / rel_sec;
            env = std::pow(std::max(0.0, 1.0 - rt), 1.9);
        } else {
            double norm = (t - atk_time) / std::max(0.1, ev.dur - atk_time);
            env = 0.86 + 0.16 * std::sin(norm * kPi);
        }

        double sum = 0.0;
        for (int v = 0; v < kVoices; ++v) {
            lfo_phase[v] += kTau * lfo_rate[v] / fs;
            double drift = std::sin(lfo_phase[v]) * 5.0;
            double freq = f0 * std::pow(2.0, (detune_c[v] + drift) / 1200.0);
            phase[v] += kTau * freq / fs;
            if (phase[v] > kTau) phase[v] -= kTau;

            double s = std::sin(phase[v])
                     + 0.38 * std::sin(2.0 * phase[v])
                     + 0.18 * std::sin(3.0 * phase[v])
                     + 0.09 * std::sin(4.0 * phase[v])
                     + 0.04 * std::sin(5.0 * phase[v]);
            sum += s;
        }
        sum /= static_cast<double>(kVoices);

        double y = out_lp.process(out_hp.process(cut_mud.process(sum))) * env;
        out[i] = y * ev.vel * 0.24;
    }
    return out;
}

// ---------------------------------------------------------------------------
// 5. Grounded Warm Low Cello / Contrabass (Arco or Marcato)
// ---------------------------------------------------------------------------
std::vector<double> render_cello_bass(const NoteEvent& ev, double fs, uint64_t seed) {
    Rng rng(seed);
    bool marcato = (ev.extra > 0.5);
    double atk_time = marcato ? 0.020 : 0.22;
    double rel_sec = marcato ? 0.16 : 0.65;
    double total_sec = ev.dur + rel_sec;
    size_t n = static_cast<size_t>(std::ceil(total_sec * fs));
    std::vector<double> out(n, 0.0);

    double f0 = midi_to_hz(ev.midi);
    double p1 = rng.uniform() * kPi;
    double p2 = rng.uniform() * kPi;

    Biquad wood_body, out_hp, out_lp;
    wood_body.set_peaking(fs, 140.0, 1.2, 3.0);
    out_hp.set_highpass(fs, 42.0, 0.707);
    out_lp.set_lowpass(fs, marcato ? 1150.0 : 780.0, 0.75);

    for (size_t i = 0; i < n; ++i) {
        double t = static_cast<double>(i) / fs;

        double env = 1.0;
        if (t < atk_time) {
            env = smoothstep(t / atk_time);
        } else if (t > ev.dur) {
            double rt = (t - ev.dur) / rel_sec;
            env = std::pow(std::max(0.0, 1.0 - rt), 1.7);
        } else if (marcato) {
            env = 0.55 + 0.45 * std::exp(-(t - atk_time) * 5.8);
        } else {
            double norm = (t - atk_time) / std::max(0.1, ev.dur - atk_time);
            env = 0.86 + 0.14 * std::sin(norm * kPi);
        }

        p1 += kTau * (f0 * 0.9985) / fs;
        p2 += kTau * (f0 * 1.0015) / fs;
        if (p1 > kTau) p1 -= kTau;
        if (p2 > kTau) p2 -= kTau;

        auto voice = [](double p) {
            return std::sin(p)
                + 0.46 * std::sin(2.0 * p)
                + 0.22 * std::sin(3.0 * p)
                + 0.10 * std::sin(4.0 * p);
        };
        double s = 0.5 * (voice(p1) + voice(p2));
        double y = out_lp.process(out_hp.process(wood_body.process(s))) * env;
        out[i] = y * ev.vel * (marcato ? 0.30 : 0.24);
    }
    return out;
}

// ---------------------------------------------------------------------------
// 6. Ethereal Sanctuary Shō / Mist Air Halo (Very Light & Airy)
// ---------------------------------------------------------------------------
std::vector<double> render_sho_pad(const NoteEvent& ev, double fs, uint64_t seed) {
    Rng rng(seed);
    double atk_time = 1.15;
    double rel_sec = 1.50;
    double total_sec = ev.dur + rel_sec;
    size_t n = static_cast<size_t>(std::ceil(total_sec * fs));
    std::vector<double> out(n, 0.0);

    double f0 = midi_to_hz(ev.midi);
    const double ratios[3] = { 1.0, 1.0016, 2.001 };
    const double gains[3]  = { 0.54, 0.36, 0.18 };
    std::array<double, 3> ph{};
    for (int k = 0; k < 3; ++k) ph[k] = rng.uniform() * kPi;

    Biquad air_bp, out_hp, out_lp;
    air_bp.set_bandpass(fs, 1600.0, 0.9);
    out_hp.set_highpass(fs, 220.0, 0.707);
    out_lp.set_lowpass(fs, 1850.0, 0.707);

    double breath_lfo = rng.uniform() * kPi;

    for (size_t i = 0; i < n; ++i) {
        double t = static_cast<double>(i) / fs;

        double env = 1.0;
        if (t < atk_time) {
            env = smoothstep(t / atk_time);
        } else if (t > ev.dur) {
            double rt = (t - ev.dur) / rel_sec;
            env = std::pow(std::max(0.0, 1.0 - rt), 2.0);
        }
        breath_lfo += kTau * 0.22 / fs;
        double swell = 0.84 + 0.16 * std::sin(breath_lfo);

        double s = 0.0;
        for (int k = 0; k < 3; ++k) {
            ph[k] += kTau * (f0 * ratios[k]) / fs;
            if (ph[k] > kTau) ph[k] -= kTau;
            s += gains[k] * std::sin(ph[k]);
        }
        double whisper = air_bp.process(rng.uniform()) * 0.042;
        double y = out_lp.process(out_hp.process(s + whisper)) * env * swell;
        out[i] = y * ev.vel * 0.15;
    }
    return out;
}

// ---------------------------------------------------------------------------
// 7. Soft Temple Rin / Sanctuary Chime (Warm Bronze)
// ---------------------------------------------------------------------------
std::vector<double> render_bell(const NoteEvent& ev, double fs, uint64_t seed) {
    Rng rng(seed);
    double total_sec = std::max(ev.dur, 2.8);
    size_t n = static_cast<size_t>(std::ceil(total_sec * fs));
    std::vector<double> out(n, 0.0);

    double f0 = midi_to_hz(ev.midi);
    const double ratios[4] = { 1.0, 1.0014, 2.756, 4.07 };
    const double amps[4]   = { 0.64, 0.44, 0.12, 0.025 };
    const double decays[4] = { 0.78, 0.86, 2.2, 4.2 };
    std::array<double, 4> ph{};
    for (int k = 0; k < 4; ++k) ph[k] = rng.uniform() * 0.2;

    Biquad lp;
    lp.set_lowpass(fs, 3200.0, 0.707);

    for (size_t i = 0; i < n; ++i) {
        double t = static_cast<double>(i) / fs;
        double atk = smoothstep(t / 0.015);
        double rel = std::min(1.0, (total_sec - t) / 0.15);
        double s = 0.0;
        for (int k = 0; k < 4; ++k) {
            ph[k] += kTau * (f0 * ratios[k]) / fs;
            if (ph[k] > kTau) ph[k] -= kTau;
            s += amps[k] * std::exp(-t * decays[k]) * std::sin(ph[k]);
        }
        out[i] = lp.process(s) * atk * rel * ev.vel * 0.22;
    }
    return out;
}

// ---------------------------------------------------------------------------
// 8. Authoritative Modal Ritual Percussion (Odaiko, Shime-daiko, Rim Ka, Wood)
// ---------------------------------------------------------------------------
std::vector<double> render_taiko(const NoteEvent& ev, double fs, uint64_t seed) {
    Rng rng(seed);
    double total_sec = 1.05;
    size_t n = static_cast<size_t>(std::ceil(total_sec * fs));
    std::vector<double> out(n, 0.0);

    double f0 = midi_to_hz(ev.midi) * (1.0 + 0.012 * rng.uniform());
    const double modes[5]  = { 1.0, 1.593, 2.136, 2.296, 2.653 };
    const double amps[5]   = { 1.0, 0.36,  0.20,  0.12,  0.07  };
    const double decays[5] = { 3.8, 7.2,   11.5,  14.0,  18.5  };
    std::array<double, 5> ph{};

    Biquad stick_bp, chest_pk, out_hp, out_lp;
    stick_bp.set_bandpass(fs, 540.0 + ev.vel * 520.0, 1.0);
    chest_pk.set_peaking(fs, 88.0, 1.1, 4.5);
    out_hp.set_highpass(fs, 36.0, 0.707);
    out_lp.set_lowpass(fs, 2400.0, 0.75);

    for (size_t i = 0; i < n; ++i) {
        double t = static_cast<double>(i) / fs;
        double atk = smoothstep(t / 0.0024);
        double sag = 1.0 + (0.34 + 0.16 * ev.vel) * std::exp(-t * 34.0);
        double mem = 0.0;
        for (int k = 0; k < 5; ++k) {
            ph[k] += kTau * (f0 * modes[k] * sag) / fs;
            if (ph[k] > kTau) ph[k] -= kTau;
            mem += amps[k] * std::exp(-t * decays[k]) * std::sin(ph[k]);
        }
        double slap = stick_bp.process(rng.uniform()) * std::exp(-t * 74.0) * (0.45 + 0.50 * ev.vel);
        double raw = mem * 0.85 + slap;
        double y = std::tanh(chest_pk.process(raw) * 1.35) * 0.90;
        y = out_lp.process(out_hp.process(y));
        double rel = std::min(1.0, (total_sec - t) / 0.06);
        out[i] = y * atk * rel * ev.vel * 0.92;
    }
    return out;
}

std::vector<double> render_shime(const NoteEvent& ev, double fs, uint64_t seed) {
    Rng rng(seed);
    bool is_rim_ka = (ev.extra > 0.5);
    double total_sec = is_rim_ka ? 0.14 : 0.30;
    size_t n = static_cast<size_t>(std::ceil(total_sec * fs));
    std::vector<double> out(n, 0.0);

    if (is_rim_ka) {
        double f1 = (940.0 + 35.0 * rng.uniform());
        double f2 = f1 * 2.31;
        double p1 = 0.0, p2 = 0.0;
        Biquad click_bp;
        click_bp.set_bandpass(fs, 2000.0, 1.4);
        for (size_t i = 0; i < n; ++i) {
            double t = static_cast<double>(i) / fs;
            p1 += kTau * f1 / fs;
            p2 += kTau * f2 / fs;
            double s = (0.62 * std::sin(p1) * std::exp(-t * 48.0)
                      + 0.34 * std::sin(p2) * std::exp(-t * 78.0)
                      + 0.45 * click_bp.process(rng.uniform()) * std::exp(-t * 140.0));
            double atk = smoothstep(t / 0.0012);
            out[i] = s * atk * ev.vel * 0.34;
        }
        return out;
    }

    double f0 = midi_to_hz(ev.midi) * (1.0 + 0.016 * rng.uniform());
    const double modes[4]  = { 1.0, 1.58, 2.15, 2.86 };
    const double amps[4]   = { 1.0, 0.44, 0.22, 0.10 };
    const double decays[4] = { 12.5, 21.0, 31.0, 42.0 };
    std::array<double, 4> ph{};

    Biquad skin_bp, out_hp, out_lp;
    skin_bp.set_bandpass(fs, 1100.0 + ev.vel * 620.0, 1.2);
    out_hp.set_highpass(fs, 90.0, 0.707);
    out_lp.set_lowpass(fs, 3400.0, 0.75);

    for (size_t i = 0; i < n; ++i) {
        double t = static_cast<double>(i) / fs;
        double atk = smoothstep(t / 0.0015);
        double sag = 1.0 + 0.24 * std::exp(-t * 62.0);
        double mem = 0.0;
        for (int k = 0; k < 4; ++k) {
            ph[k] += kTau * (f0 * modes[k] * sag) / fs;
            mem += amps[k] * std::exp(-t * decays[k]) * std::sin(ph[k]);
        }
        double transient = skin_bp.process(rng.uniform()) * std::exp(-t * 125.0) * 0.50;
        double y = out_lp.process(out_hp.process(mem * 0.76 + transient));
        double rel = std::min(1.0, (total_sec - t) / 0.025);
        out[i] = y * atk * rel * ev.vel * 0.62;
    }
    return out;
}

std::vector<double> render_wood(const NoteEvent& ev, double fs, uint64_t seed) {
    Rng rng(seed);
    double total_sec = 0.16;
    size_t n = static_cast<size_t>(std::ceil(total_sec * fs));
    std::vector<double> out(n, 0.0);

    double f0 = midi_to_hz(ev.midi) * (1.0 + 0.012 * rng.uniform());
    const double modes[3]  = { 1.0, 2.58, 4.12 };
    const double amps[3]   = { 0.80, 0.32, 0.10 };
    const double decays[3] = { 34.0, 56.0, 92.0 };
    std::array<double, 3> ph{};

    Biquad clack_bp, out_lp;
    clack_bp.set_bandpass(fs, 1750.0, 1.7);
    out_lp.set_lowpass(fs, 4000.0, 0.707);

    for (size_t i = 0; i < n; ++i) {
        double t = static_cast<double>(i) / fs;
        double atk = smoothstep(t / 0.0010);
        double s = 0.0;
        for (int k = 0; k < 3; ++k) {
            ph[k] += kTau * (f0 * modes[k]) / fs;
            s += amps[k] * std::exp(-t * decays[k]) * std::sin(ph[k]);
        }
        double clack = clack_bp.process(rng.uniform()) * std::exp(-t * 170.0) * 0.30;
        out[i] = out_lp.process(s + clack) * atk * ev.vel * 0.32;
    }
    return out;
}

// ---------------------------------------------------------------------------
// 9. 8-Channel Hadamard FDN Sanctuary Hall Reverb + Early Reflections
// ---------------------------------------------------------------------------
void apply_fdn_reverb(
    const StereoBuf& send,
    StereoBuf& dry_and_out,
    double fs,
    double wet_gain,
    double rt60,
    bool loop_mode
) {
    size_t n = send.l.size();
    if (n == 0) return;
    size_t predelay_len = static_cast<size_t>(std::round(0.024 * fs));
    std::vector<double> pd_l(predelay_len, 0.0), pd_r(predelay_len, 0.0);
    size_t pd_idx = 0;

    const double er_ms_l[6] = { 11.3, 17.8, 24.1, 31.4, 38.7, 45.2 };
    const double er_ms_r[6] = { 13.1, 19.4, 26.8, 33.9, 41.2, 47.6 };
    const double er_g[6]    = { 0.22, 0.17, 0.14, 0.11, 0.08, 0.06 };
    size_t er_max = static_cast<size_t>(std::ceil(0.055 * fs)) + 8;
    std::vector<double> er_buf_l(er_max, 0.0), er_buf_r(er_max, 0.0);
    size_t er_idx = 0;

    const int base_primes[8] = { 1487, 1741, 2027, 2333, 2659, 2999, 3347, 3709 };
    std::array<std::vector<double>, 8> lines;
    std::array<size_t, 8> pos{};
    std::array<double, 8> fb_gain{};
    std::array<double, 8> lp{};

    double scale = fs / 48000.0;
    for (int c = 0; c < 8; ++c) {
        size_t len = std::max<size_t>(64, static_cast<size_t>(std::round(base_primes[c] * scale)));
        lines[c].assign(len, 0.0);
        pos[c] = 0;
        double d_sec = static_cast<double>(len) / fs;
        fb_gain[c] = std::pow(10.0, -3.0 * d_sec / std::max(0.4, rt60));
        lp[c] = 0.0;
    }

    double damp = 0.38;
    Biquad ret_hp_l, ret_hp_r, ret_lp_l, ret_lp_r;
    ret_hp_l.set_highpass(fs, 165.0, 0.707);
    ret_hp_r.set_highpass(fs, 165.0, 0.707);
    ret_lp_l.set_lowpass(fs, 4200.0, 0.707);
    ret_lp_r.set_lowpass(fs, 4200.0, 0.707);

    constexpr double kInvSqrt8 = 0.35355339059327376;

    auto step_sample = [&](double in_l, double in_r, double& out_wet_l, double& out_wet_r) {
        er_buf_l[er_idx] = in_l;
        er_buf_r[er_idx] = in_r;
        double er_l = 0.0, er_r = 0.0;
        for (int t = 0; t < 6; ++t) {
            size_t dl = static_cast<size_t>(std::round(er_ms_l[t] * 0.001 * fs));
            size_t dr = static_cast<size_t>(std::round(er_ms_r[t] * 0.001 * fs));
            er_l += er_buf_l[(er_idx + er_max - dl) % er_max] * er_g[t];
            er_r += er_buf_r[(er_idx + er_max - dr) % er_max] * er_g[t];
        }
        er_idx = (er_idx + 1) % er_max;

        double d_l = pd_l[pd_idx];
        double d_r = pd_r[pd_idx];
        pd_l[pd_idx] = in_l;
        pd_r[pd_idx] = in_r;
        pd_idx = (pd_idx + 1) % predelay_len;

        double x[8];
        for (int c = 0; c < 8; ++c) x[c] = lines[c][pos[c]];

        double a[8], b[8], y[8];
        for (int k = 0; k < 8; k += 2) {
            a[k]     = x[k] + x[k + 1];
            a[k + 1] = x[k] - x[k + 1];
        }
        for (int k = 0; k < 8; k += 4) {
            b[k]     = a[k] + a[k + 2];
            b[k + 1] = a[k + 1] + a[k + 3];
            b[k + 2] = a[k] - a[k + 2];
            b[k + 3] = a[k + 1] - a[k + 3];
        }
        for (int k = 0; k < 4; ++k) {
            y[k]     = (b[k] + b[k + 4]) * kInvSqrt8;
            y[k + 4] = (b[k] - b[k + 4]) * kInvSqrt8;
        }

        double inj[8] = {
            d_l, d_r, d_l * 0.7 + d_r * 0.3, d_r * 0.7 + d_l * 0.3,
            -d_l * 0.6, -d_r * 0.6, d_l * 0.5 - d_r * 0.5, d_r * 0.5 - d_l * 0.5
        };
        for (int c = 0; c < 8; ++c) {
            lp[c] = (1.0 - damp) * y[c] + damp * lp[c];
            lines[c][pos[c]] = lp[c] * fb_gain[c] + inj[c] * 0.35;
            pos[c] = (pos[c] + 1) % lines[c].size();
        }

        double late_l = (x[0] + x[2] - x[4] + x[6]) * 0.35;
        double late_r = (x[1] + x[3] + x[5] - x[7]) * 0.35;

        out_wet_l = ret_lp_l.process(ret_hp_l.process(er_l * 0.40 + late_l));
        out_wet_r = ret_lp_r.process(ret_hp_r.process(er_r * 0.40 + late_r));
    };

    if (loop_mode) {
        // Pre-roll FDN reverb with the tail of the loop so sample 0 starts in steady-state equilibrium.
        size_t preroll = std::min(n, static_cast<size_t>(std::round(std::max(8.0, rt60 * 4.0) * fs)));
        size_t start_idx = n - preroll;
        double dummy_l = 0.0, dummy_r = 0.0;
        for (size_t i = start_idx; i < n; ++i) {
            step_sample(send.l[i], send.r[i], dummy_l, dummy_r);
        }
    }

    for (size_t i = 0; i < n; ++i) {
        double wet_l = 0.0, wet_r = 0.0;
        step_sample(send.l[i], send.r[i], wet_l, wet_r);
        dry_and_out.l[i] += wet_l * wet_gain;
        dry_and_out.r[i] += wet_r * wet_gain;
    }
}

// ---------------------------------------------------------------------------
// 10. Mastering Bus (DC Block, Optional SFX Headroom EQ, Glue Comp, Soft Ceiling)
// ---------------------------------------------------------------------------
void master_bus(
    StereoBuf& mix,
    double fs,
    double sfx_scoop_db,
    double high_shelf_db,
    double master_gain,
    bool loop_mode
) {
    size_t n = mix.l.size();
    if (n == 0) return;
    Biquad hp_l, hp_r, scoop_l, scoop_r, shelf_l, shelf_r;
    hp_l.set_highpass(fs, 26.0, 0.707);
    hp_r.set_highpass(fs, 26.0, 0.707);
    scoop_l.set_peaking(fs, 3300.0, 0.85, sfx_scoop_db);
    scoop_r.set_peaking(fs, 3300.0, 0.85, sfx_scoop_db);
    shelf_l.set_highshelf(fs, 5800.0, 0.75, high_shelf_db);
    shelf_r.set_highshelf(fs, 5800.0, 0.75, high_shelf_db);

    double env = 0.0;
    double atk_a = std::exp(-1.0 / (0.022 * fs));
    double rel_a = std::exp(-1.0 / (0.200 * fs));
    double comp_thresh = 0.28;
    double comp_ratio = 1.8;

    size_t fade_in = static_cast<size_t>(0.022 * fs);
    size_t fade_out = static_cast<size_t>(0.260 * fs);

    auto process_frame = [&](double in_l, double in_r, double& out_l, double& out_r) {
        double l = hp_l.process(in_l);
        double r = hp_r.process(in_r);

        if (std::abs(sfx_scoop_db) > 0.01) {
            l = scoop_l.process(l);
            r = scoop_r.process(r);
        }
        if (std::abs(high_shelf_db) > 0.01) {
            l = shelf_l.process(l);
            r = shelf_r.process(r);
        }

        double level = std::max(std::abs(l), std::abs(r));
        if (level > env) env = atk_a * env + (1.0 - atk_a) * level;
        else             env = rel_a * env + (1.0 - rel_a) * level;

        double gr = 1.0;
        if (env > comp_thresh) {
            double over = env / comp_thresh;
            double target = std::pow(over, 1.0 / comp_ratio);
            gr = target / over;
        }

        l *= gr * master_gain;
        r *= gr * master_gain;

        constexpr double kCeiling = 0.75; // ~ -2.5 dBFS headroom ceiling
        auto soft_limit = [](double x) {
            double ax = std::abs(x);
            if (ax <= 0.58) return x;
            double excess = (ax - 0.58) / (kCeiling - 0.58);
            double shaped = 0.58 + (kCeiling - 0.58) * std::tanh(excess);
            return std::copysign(shaped, x);
        };
        out_l = soft_limit(l);
        out_r = soft_limit(r);
    };

    if (loop_mode) {
        // Pre-roll filters & compressor envelope with the last 4 seconds of the loop
        // so sample 0 matches the steady-state dynamics/phase of sample n-1 with zero fade.
        size_t preroll = std::min(n, static_cast<size_t>(std::round(4.0 * fs)));
        size_t start_idx = n - preroll;
        double dl = 0.0, dr = 0.0;
        for (size_t i = start_idx; i < n; ++i) {
            process_frame(mix.l[i], mix.r[i], dl, dr);
        }
    }

    for (size_t i = 0; i < n; ++i) {
        double l = 0.0, r = 0.0;
        process_frame(mix.l[i], mix.r[i], l, r);

        double edge = 1.0;
        if (!loop_mode) {
            if (i < fade_in) {
                edge = smoothstep(static_cast<double>(i) / static_cast<double>(fade_in));
            } else if (i + fade_out >= n) {
                edge = smoothstep(static_cast<double>(n - 1 - i) / static_cast<double>(fade_out));
            }
        }

        mix.l[i] = l * edge;
        mix.r[i] = r * edge;
    }
}

bool write_wav16(const std::string& path, const StereoBuf& buf, uint32_t sample_rate) {
    std::ofstream out(path, std::ios::binary);
    if (!out) return false;
    uint32_t num_frames = static_cast<uint32_t>(buf.l.size());
    uint16_t channels = 2;
    uint16_t bits = 16;
    uint32_t byte_rate = sample_rate * channels * (bits / 8);
    uint16_t block_align = channels * (bits / 8);
    uint32_t data_size = num_frames * block_align;
    uint32_t riff_size = 36 + data_size;

    auto w32 = [&](uint32_t v) {
        char b[4] = {
            static_cast<char>(v & 0xFF),
            static_cast<char>((v >> 8) & 0xFF),
            static_cast<char>((v >> 16) & 0xFF),
            static_cast<char>((v >> 24) & 0xFF)
        };
        out.write(b, 4);
    };
    auto w16 = [&](uint16_t v) {
        char b[2] = {
            static_cast<char>(v & 0xFF),
            static_cast<char>((v >> 8) & 0xFF)
        };
        out.write(b, 2);
    };

    out.write("RIFF", 4);
    w32(riff_size);
    out.write("WAVE", 4);
    out.write("fmt ", 4);
    w32(16);
    w16(1);
    w16(channels);
    w32(sample_rate);
    w32(byte_rate);
    w16(block_align);
    w16(bits);
    out.write("data", 4);
    w32(data_size);

    std::vector<int16_t> interleaved(num_frames * 2);
    Rng dither_rng(0x5645494C57415244ULL);
    for (uint32_t i = 0; i < num_frames; ++i) {
        double dl = (dither_rng.uniform() + dither_rng.uniform()) * (0.5 / 32768.0);
        double dr = (dither_rng.uniform() + dither_rng.uniform()) * (0.5 / 32768.0);
        double sl = std::clamp(buf.l[i] + dl, -0.9999, 0.9999);
        double sr = std::clamp(buf.r[i] + dr, -0.9999, 0.9999);
        interleaved[i * 2]     = static_cast<int16_t>(std::lrint(sl * 32767.0));
        interleaved[i * 2 + 1] = static_cast<int16_t>(std::lrint(sr * 32767.0));
    }
    out.write(reinterpret_cast<const char*>(interleaved.data()),
              static_cast<std::streamsize>(interleaved.size() * sizeof(int16_t)));
    return static_cast<bool>(out);
}

} // namespace

int main(int argc, char** argv) {
    if (argc < 3) {
        std::cerr << "Usage: synth_engine <event_file.txt> <output.wav> [--stems <dir>]\n";
        return 2;
    }
    std::string in_path = argv[1];
    std::string out_path = argv[2];
    std::string stems_dir;
    if (argc >= 5 && std::string(argv[3]) == "--stems") {
        stems_dir = argv[4];
    }

    std::ifstream in(in_path);
    if (!in) {
        std::cerr << "Failed to open event file: " << in_path << "\n";
        return 1;
    }

    uint32_t sample_rate = 48000;
    double duration = 26.0;
    double reverb_wet = 0.42;
    double reverb_rt60 = 2.1;
    double sfx_scoop_db = 0.0;
    double high_shelf_db = -1.2;
    double master_gain = 1.0;
    uint64_t base_seed = 119001ULL;
    bool loop_mode = false;
    std::vector<NoteEvent> events;

    std::string line;
    while (std::getline(in, line)) {
        if (line.empty() || line[0] == '#') continue;
        std::istringstream ss(line);
        std::string cmd;
        ss >> cmd;
        if (cmd == "RATE") ss >> sample_rate;
        else if (cmd == "DURATION") ss >> duration;
        else if (cmd == "REVERB_WET") ss >> reverb_wet;
        else if (cmd == "REVERB_RT60") ss >> reverb_rt60;
        else if (cmd == "SFX_SCOOP_DB") ss >> sfx_scoop_db;
        else if (cmd == "HIGH_SHELF_DB") ss >> high_shelf_db;
        else if (cmd == "MASTER_GAIN") ss >> master_gain;
        else if (cmd == "SEED") ss >> base_seed;
        else if (cmd == "LOOP_MODE") {
            int lm = 0;
            ss >> lm;
            loop_mode = (lm != 0);
        }
        else if (cmd == "NOTE") {
            NoteEvent ev;
            ss >> ev.inst >> ev.start >> ev.dur >> ev.midi >> ev.vel >> ev.pan >> ev.reverb >> ev.bend >> ev.extra;
            events.push_back(ev);
        }
    }

    double fs = static_cast<double>(sample_rate);
    size_t total_samples = static_cast<size_t>(std::round(duration * fs));
    StereoBuf mix(total_samples);
    StereoBuf rev_send(total_samples);

    std::map<std::string, StereoBuf> stems;
    std::map<std::string, StereoBuf> stem_sends;

    for (size_t idx = 0; idx < events.size(); ++idx) {
        const auto& ev = events[idx];
        uint64_t seed = base_seed + idx * 104729ULL + static_cast<uint64_t>(ev.midi * 97.0);
        Rng jitter_rng(seed ^ 0xA5A5A5A5ULL);
        // Subtle human micro-timing (±3.5 ms) on non-downbeat accompaniment & drums
        double human_offset = 0.0;
        if (ev.start > 0.05 && (ev.inst == "koto" || ev.inst == "shamisen" || ev.inst == "shime" || ev.inst == "wood")) {
            human_offset = jitter_rng.uniform() * 0.0045;
        }
        // Subtle pitch-tracked stereo bloom for koto (low slightly left, high slightly right)
        double pan = ev.pan;
        if (ev.inst == "koto") {
            pan = std::clamp(pan + (ev.midi - 62.0) * 0.015, -0.75, 0.75);
        }

        std::vector<double> mono;
        if (ev.inst == "koto") mono = render_plucked(ev, fs, false, seed);
        else if (ev.inst == "shamisen") mono = render_plucked(ev, fs, true, seed);
        else if (ev.inst == "flute") mono = render_flute(ev, fs, seed);
        else if (ev.inst == "erhu") mono = render_erhu(ev, fs, seed);
        else if (ev.inst == "strings") mono = render_strings(ev, fs, seed);
        else if (ev.inst == "cello_bass") mono = render_cello_bass(ev, fs, seed);
        else if (ev.inst == "sho_pad") mono = render_sho_pad(ev, fs, seed);
        else if (ev.inst == "bell") mono = render_bell(ev, fs, seed);
        else if (ev.inst == "taiko") mono = render_taiko(ev, fs, seed);
        else if (ev.inst == "shime") mono = render_shime(ev, fs, seed);
        else if (ev.inst == "wood") mono = render_wood(ev, fs, seed);
        else {
            std::cerr << "Unknown instrument: " << ev.inst << "\n";
            return 1;
        }

        size_t start_s = static_cast<size_t>(std::max(0.0, std::round((ev.start + human_offset) * fs)));
        if (loop_mode && total_samples > 0) {
            start_s %= total_samples;
        }
        add_mono_to_stereo(mix, rev_send, mono, start_s, 1.0, pan, ev.reverb, loop_mode);

        if (!stems_dir.empty()) {
            auto it = stems.find(ev.inst);
            if (it == stems.end()) {
                it = stems.emplace(ev.inst, StereoBuf(total_samples)).first;
                stem_sends.emplace(ev.inst, StereoBuf(total_samples));
            }
            add_mono_to_stereo(it->second, stem_sends[ev.inst], mono, start_s, 1.0, pan, ev.reverb, loop_mode);
        }
    }

    apply_fdn_reverb(rev_send, mix, fs, reverb_wet, reverb_rt60, loop_mode);
    master_bus(mix, fs, sfx_scoop_db, high_shelf_db, master_gain, loop_mode);

    if (!write_wav16(out_path, mix, sample_rate)) {
        std::cerr << "Failed to write WAV: " << out_path << "\n";
        return 1;
    }

    if (!stems_dir.empty()) {
        for (auto& kv : stems) {
            apply_fdn_reverb(stem_sends[kv.first], kv.second, fs, reverb_wet, reverb_rt60, loop_mode);
            master_bus(kv.second, fs, sfx_scoop_db, high_shelf_db, master_gain, loop_mode);
            write_wav16(stems_dir + "/" + kv.first + ".wav", kv.second, sample_rate);
        }
    }

    double peak = 0.0;
    double sum_sq = 0.0;
    for (size_t i = 0; i < total_samples; ++i) {
        peak = std::max(peak, std::max(std::abs(mix.l[i]), std::abs(mix.r[i])));
        sum_sq += mix.l[i] * mix.l[i] + mix.r[i] * mix.r[i];
    }
    double rms = std::sqrt(sum_sq / (2.0 * static_cast<double>(total_samples)));
    double peak_db = 20.0 * std::log10(std::max(1e-12, peak));
    double rms_db = 20.0 * std::log10(std::max(1e-12, rms));
    std::cout << std::fixed << std::setprecision(2)
              << "Rendered " << out_path << " (" << duration << "s, " << events.size()
              << " notes, peak=" << peak_db << " dBFS, rms=" << rms_db << " dBFS)\n";
    return 0;
}

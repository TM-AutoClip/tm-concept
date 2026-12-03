"""TM Concept: "Sesi temizle" with noisereduce (music 5, 3 Dec 2026; run by NoiseReduceCleaner with the app's soundclean environment).

Spectral gating (noisereduce 3.0.3, MIT, Tim Sainburg; numpy and scipy, on the processor): the noise is the piece's own quietest tenth (its
2048-sample frames of lowest loudness, where a made piece's steady hiss shows most), each channel is gated against it in its stationary mode
with an FFT of 2048 points (its README: suited to music), and the noise is lowered by 80 % rather than removed (prop_decrease 0.8: fewer
"musical noise" artefacts). Measured on a fixture (music 5): hiss at -55 dBFS in a gap went down to -68 dBFS. It reads and writes 32-bit float
WAV (the app decodes the piece and writes the FLAC with ffmpeg) and never changes the level otherwise. Stages are printed as "TMC: ..."
lines, a failure as one "TMC-E-<CODE>: ..." line before exit code 2 (tmc_music).
"""
import argparse
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)

from tmc_music import fail, report, stage  # noqa: E402  (after the path above; the script runs with -I)

FRAME = 2048
QUIET_SHARE = 0.1
PROP_DECREASE = 0.8
N_FFT = 2048


def noise_profile(audio):
    """The piece's quietest tenth of frames (by their mean square over the channels), in time order: the noise the gate learns."""
    import numpy as np

    count = audio.shape[0] // FRAME
    if count < 2:
        fail("SHORT", "the piece is too short to learn its noise from (%d samples)" % audio.shape[0])
    frames = audio[: count * FRAME].reshape(count, FRAME, audio.shape[1])
    power = np.mean(frames ** 2, axis=(1, 2))
    quiet = np.sort(np.argsort(power)[: max(1, int(count * QUIET_SHARE))])
    return np.concatenate([frames[i] for i in quiet])


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--in", dest="source", required=True)
    parser.add_argument("--out", required=True)
    parser.add_argument("--work", required=True)
    args = parser.parse_args()

    stage("loading noisereduce")
    import noisereduce
    import numpy as np
    import soundfile as sf

    audio, rate = sf.read(args.source, dtype="float32", always_2d=True)
    stage("learning the noise from the quietest %d %% of the piece" % round(QUIET_SHARE * 100))
    profile = noise_profile(audio)
    cleaned = np.empty_like(audio)
    for channel in range(audio.shape[1]):
        stage("cleaning channel %d of %d" % (channel + 1, audio.shape[1]))
        cleaned[:, channel] = noisereduce.reduce_noise(y=audio[:, channel], sr=rate, y_noise=profile[:, channel], stationary=True,
                                                       prop_decrease=PROP_DECREASE, n_fft=N_FFT, tmp_folder=args.work, n_jobs=1)
    if not np.all(np.isfinite(cleaned)):
        fail("OUTPUT", "the cleaned piece has samples that are not numbers")
    stage("writing the cleaned piece")
    sf.write(args.out, cleaned, rate, subtype="FLOAT")
    stage("done")


if __name__ == "__main__":
    try:
        main()
    except SystemExit:
        raise
    except Exception as error:  # noqa: BLE001 - every failure is reported in one line
        report(error)

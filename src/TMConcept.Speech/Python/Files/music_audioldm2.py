"""TM Concept: one AudioLDM 2 piece (28 Nov 2026, run by AudioLdm2Generator with the app's audioldm2 environment).

Loads the diffusers AudioLDM2Pipeline from the model's folder in float16 (offline), on a card of 8 GB or more whole, on a smaller one with
accelerate's model offload (only the working part on the card), switches to the DPM-Solver++ scheduler, makes one piece and writes it as a
16-bit WAV (16 kHz, mono). Stages are printed as "TMC: ..." lines, a failure as one "TMC-E-<CODE>: ..." line before exit code 2. Progress
(0.1.61): one stage, the denoising steps, from the pipeline's own step callback (tmc_progress). Music 1 (2 Dec 2026): --steps, --guidance
and --candidates are the model's settings (the app passes them; the defaults here are the recommended ones); with more than one candidate
they are ranked against the prompt (CLAP) and the best one is written. The ranking is the pipeline's own score_waveforms with SciPy's
polyphase resampling in place of librosa's (review of music 1: diffusers 0.32.2 ranks only when librosa is installed, otherwise it returns
the candidates unranked, and the audioldm2 environment has SciPy, not librosa). Music 2 (3 Dec 2026): the negative prompt comes from
--negative-file (UTF-8, written by the app from the user's form; empty = none); without the argument it is the documentation's "Low quality.".
"""
import argparse
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)

from tmc_music import fail, report, stage  # noqa: E402  (after the path above; the script runs with -I)
from tmc_progress import Reporter  # noqa: E402

# A card below this much memory gets the model offload (AudioLDM 2 Large holds about 3 GB of weights in float16).
WHOLE_ON_CARD_BYTES = 7.5 * 1024 ** 3
NEGATIVE = "Low quality."


def clap_ranker(pipe):
    """The pipeline's score_waveforms without librosa: the candidates resampled to CLAP's rate by SciPy, scored against the prompt by the
    pipeline's CLAP model (its text_encoder) and returned best first. The pipeline calls it with keywords when more than one candidate is
    made; it changes nothing but the resampler."""
    from math import gcd

    import torch
    from scipy.signal import resample_poly

    def rank(text, audio, num_waveforms_per_prompt, device, dtype):
        source = pipe.vocoder.config.sampling_rate
        target = pipe.feature_extractor.sampling_rate
        common = gcd(int(source), int(target))
        waves = resample_poly(audio.float().numpy(), int(target) // common, int(source) // common, axis=-1)
        stage("ranking %d candidates against the prompt (CLAP)" % audio.shape[0])
        inputs = pipe.tokenizer(text, return_tensors="pt", padding=True)
        inputs["input_features"] = pipe.feature_extractor(list(waves), return_tensors="pt", sampling_rate=target).input_features.type(dtype)
        inputs = inputs.to(device)
        scores = pipe.text_encoder(**inputs).logits_per_text
        order = torch.argsort(scores, dim=1, descending=True)[:, :num_waveforms_per_prompt]
        return torch.index_select(audio, 0, order.reshape(-1).cpu())

    return rank


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--model", required=True)
    parser.add_argument("--prompt-file", required=True)
    parser.add_argument("--seconds", type=float, required=True)
    parser.add_argument("--seed", type=int, required=True)
    parser.add_argument("--out", required=True)
    parser.add_argument("--steps", type=int, default=50)
    parser.add_argument("--guidance", type=float, default=3.5)
    parser.add_argument("--candidates", type=int, default=1)
    parser.add_argument("--negative-file", default=None)
    args = parser.parse_args()

    with open(args.prompt_file, encoding="utf-8") as handle:
        prompt = handle.read().strip()
    if not prompt:
        fail("PROMPT", "the prompt is empty")
    negative = NEGATIVE
    if args.negative_file is not None:
        with open(args.negative_file, encoding="utf-8") as handle:
            negative = handle.read().strip() or None
    if not os.path.isfile(os.path.join(args.model, "model_index.json")):
        fail("MISSING", "the model folder has no model_index.json: " + args.model)

    stage("loading PyTorch")
    import numpy as np
    import soundfile as sf
    import torch
    from diffusers import AudioLDM2Pipeline, DPMSolverMultistepScheduler

    if not torch.cuda.is_available():
        fail("CUDA", "PyTorch sees no NVIDIA graphics card (CUDA)")

    stage("loading the model")
    pipe = AudioLDM2Pipeline.from_pretrained(args.model, torch_dtype=torch.float16, use_safetensors=True, local_files_only=True)
    pipe.scheduler = DPMSolverMultistepScheduler.from_config(pipe.scheduler.config)
    pipe.set_progress_bar_config(disable=True)
    # More than one candidate: ranked by CLAP without librosa (the instance's method replaces the class's, which needs it).
    pipe.score_waveforms = clap_ranker(pipe)
    total = torch.cuda.get_device_properties(0).total_memory
    if total < WHOLE_ON_CARD_BYTES:
        stage("model offload (a %.1f GB card)" % (total / 1024 ** 3))
        pipe.enable_model_cpu_offload()
    else:
        pipe.to("cuda")

    generator = torch.Generator("cuda").manual_seed(args.seed)
    stage("making %d s in %d steps" % (round(args.seconds), args.steps))
    progress = Reporter(1)
    progress.begin(1, "steps", args.steps)
    with torch.inference_mode():
        # The pipeline calls back after each step with its index (0-based).
        audio = pipe(prompt, negative_prompt=negative, num_inference_steps=args.steps, audio_length_in_s=args.seconds, guidance_scale=args.guidance,
                     num_waveforms_per_prompt=max(1, args.candidates), generator=generator, callback=lambda index, _t, _latents: progress.update(index + 1),
                     callback_steps=1).audios[0]
    progress.finish()

    stage("writing the piece")
    samples = np.asarray(audio, dtype=np.float32)
    peak = float(np.max(np.abs(samples))) if samples.size else 0.0
    if peak > 1.0:
        samples = samples / peak
    sf.write(args.out, samples, pipe.vocoder.config.sampling_rate, subtype="PCM_16")
    stage("done")


if __name__ == "__main__":
    try:
        main()
    except SystemExit:
        raise
    except Exception as error:  # noqa: BLE001 - every failure is reported in one line
        report(error)

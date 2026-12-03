"""TM Concept: one YuE 1 piece (28 Nov 2026, run by YueGenerator with the app's yue environment).

Runs YuE-exllamav2's three stages from its pinned source folder (--code: src/yue) as child processes of this Python, in the piece's folder:
stage 1 (--stage1: the 7B or 0.5B model, or with --exl2 its 4.25-bit exllamav2 quantisation with a Q4 cache), stage 2 (--stage2: the 1B model,
or with --exl2 its 8-bit quantisation with a Q8 cache) and the post-processing with the codec's weights (--xcodec). Two segments. The prompt
is its genre tags; the words (--lyrics-file) become its sections ("[verse]", "[chorus]"...: the user's own tags are kept, plain paragraphs
alternate verse and chorus); an empty file gives an instrumental structure with "instrumental" added to the tags. The post-processing runs
through this script again so that its MP3 files are written and read as WAV with soundfile (no FFmpeg needed). The final mix is cut to
--seconds and written as a 32-bit float WAV (music 5: no gain, the app levels it). Stages are printed as "TMC: ..." lines, a failure as one "TMC-E-<CODE>: ..." line before exit code 2.

Progress (0.1.61): every stage runs through this script (--child <stage> <YuE's script> ...), which hooks a counter into the libraries before
YuE's own script runs (YuE's files are not changed) and prints "TMC-P: ..." lines (tmc_progress): stage 1 counts the generated tokens of all
segments (exllamav2: each sampled token's forward, a segment starts with its prompt's forward; transformers: each generation step, a segment
starts with its generate call; a segment that ends early jumps to the next one), stage 2 the 6-second blocks (300 frames each) of the two
tracks, from the frames refined so far (one frame of every block in a batch per forward or generate call), and the decoding has no count.
"""
import argparse
import glob
import os
import re
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
if HERE not in sys.path:
    sys.path.insert(0, HERE)

from tmc_music import blocks, fail, report, stage, write_piece  # noqa: E402  (after the path above; the script runs with -I)
from tmc_progress import MARK, Reporter, count_generation_steps, follow_exllamav2, follow_generate_calls  # noqa: E402

STAGES = 3
BLOCK_FRAMES = 300
TRACKS = ("vtrack.npy", "itrack.npy")
# YuE's own split of the lyrics into segments (infer_stage1.py, split_lyrics).
SEGMENT = re.compile(r"\[(\w+)\](.*?)(?=\[|\Z)", re.DOTALL)


def sections(text):
    """The user's words as YuE's sections, one "[tag]" line before each block, ending with a newline."""
    found, _ = blocks(text)
    return "".join("[" + (re.sub(r"[^a-z0-9]+", "_", tag.lower()).strip("_") or "verse") + "]\n" + "\n".join(lines) + "\n\n" for tag, lines in found)


def run_stage(name, command, work):
    """Runs one stage, passing its output on (the log's tail); a card out of memory in it is a memory failure."""
    stage(name)
    process = subprocess.Popen(command, cwd=work, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding="utf-8", errors="replace")
    memory = False
    last = ""
    for line in process.stdout:
        sys.stdout.write(line)
        sys.stdout.flush()
        if line.strip() and not line.startswith(MARK):
            last = line.strip()
        if "out of memory" in line.lower() or "OutOfMemoryError" in line:
            memory = True
    code = process.wait()
    if code != 0:
        if memory:
            fail("MEMORY", "the graphics card ran out of memory in " + name)
        fail("STAGE", name + " ended with " + str(code) + (": " + last[:300] if last else ""))


def options(rest):
    """The YuE arguments a counter needs (the stage scripts take the same list)."""
    parser = argparse.ArgumentParser(add_help=False, allow_abbrev=False)
    parser.add_argument("--run_n_segments", type=int, default=2)
    parser.add_argument("--max_new_tokens", type=int, default=3000)
    parser.add_argument("--lyrics_txt", default="")
    parser.add_argument("--output_dir", default="")
    return parser.parse_known_args(rest)[0]


def count_tokens(reporter, known):
    """Stage 1: the generated tokens of all segments (each at most --max_new_tokens)."""
    with open(known.lyrics_txt, encoding="utf-8") as handle:
        segments = max(1, min(known.run_n_segments, len(SEGMENT.findall(handle.read()))))
    each = max(1, known.max_new_tokens)
    reporter.begin(1, "tokens", segments * each)
    state = {"segment": -1, "tokens": 0}

    def show():
        reporter.update(max(0, state["segment"]) * each + min(state["tokens"], each))

    def segment(*_):
        state["segment"], state["tokens"] = state["segment"] + 1, 0
        show()

    def token():
        state["tokens"] += 1
        show()

    follow_exllamav2(lambda ids, prompt: segment() if prompt else token())
    follow_generate_calls(segment)
    count_generation_steps(token)


def count_blocks(reporter, known):
    """Stage 2: the 6-second blocks of the two tracks, from the frames refined so far."""
    import numpy as np

    frames = [int(np.load(os.path.join(known.output_dir, "stage1", name), mmap_mode="r").shape[-1]) for name in TRACKS]
    total = max(1, sum(frames))
    count = sum(-(-f // BLOCK_FRAMES) for f in frames)
    reporter.begin(2, "blocks", count)
    state = {"frames": 0}

    def frame(ids):
        shape = getattr(ids, "shape", None)
        state["frames"] += int(shape[0]) if shape is not None and len(shape) > 1 else 1
        reporter.update(state["frames"] * count // total)

    follow_exllamav2(lambda ids, prompt: frame(ids) if prompt else None)
    follow_generate_calls(frame)


def child(stage_number, script, rest):
    """One of YuE's stages in this process, with its counter hooked in first (stage 3, the decoding, through post)."""
    import runpy

    reporter = Reporter(STAGES)
    known = options(rest)
    if stage_number == "1":
        count_tokens(reporter, known)
    elif stage_number == "2":
        count_blocks(reporter, known)
    else:
        reporter.begin(3, "decoding")
        post(script, rest)
        return
    sys.path.insert(0, os.path.dirname(script))
    sys.argv = [script] + rest
    runpy.run_path(script, run_name="__main__")
    reporter.finish()


def post(script, rest):
    """The post-processing in this process, with torchaudio's save and load going through soundfile as WAV."""
    import runpy

    import soundfile as sf
    import torch
    import torchaudio

    def save(path, tensor, sample_rate, *args, **kwargs):
        data = tensor.detach().cpu().float()
        data = data.unsqueeze(0) if data.dim() == 1 else data
        # Music 5: the stems and the mix stay float between YuE's steps (no rounding to 16 bits before the app levels the piece).
        sf.write(str(path), data.numpy().T, int(sample_rate), format="WAV", subtype="FLOAT")

    def load(path, *args, **kwargs):
        data, rate = sf.read(str(path), dtype="float32", always_2d=True)
        return torch.from_numpy(data.T.copy()), rate

    torchaudio.save = save
    torchaudio.load = load
    sys.path.insert(0, os.path.dirname(script))
    sys.argv = [script] + rest
    runpy.run_path(script, run_name="__main__")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--model", required=True)
    parser.add_argument("--prompt-file", required=True)
    parser.add_argument("--lyrics-file", required=True)
    parser.add_argument("--seconds", type=float, required=True)
    parser.add_argument("--seed", type=int, required=True)
    parser.add_argument("--out", required=True)
    parser.add_argument("--code", required=True)
    parser.add_argument("--stage1", required=True)
    parser.add_argument("--stage2", required=True)
    parser.add_argument("--xcodec", required=True)
    parser.add_argument("--exl2", action="store_true")
    args = parser.parse_args()

    with open(args.prompt_file, encoding="utf-8") as handle:
        genres = handle.read().strip()
    with open(args.lyrics_file, encoding="utf-8") as handle:
        words = handle.read().strip()
    if not genres:
        fail("PROMPT", "the prompt is empty")
    yue = os.path.join(args.code, "src", "yue")
    for need in (os.path.join(yue, "infer_stage1.py"), os.path.join(args.stage1, "tokenizer.model"), os.path.join(args.stage2, "tokenizer.model"),
                 os.path.join(args.xcodec, "final_ckpt", "ckpt_00360000.pth"), os.path.join(args.xcodec, "decoders", "decoder_151000.pth")):
        if not os.path.isfile(need):
            fail("MISSING", "a file of the model is missing: " + need)

    work = os.path.dirname(os.path.abspath(args.out))
    output = os.path.join(work, "yue")
    genre_file = os.path.join(work, "genre.txt")
    lyrics_file = os.path.join(work, "yue-lyrics.txt")
    with open(genre_file, "w", encoding="utf-8") as handle:
        handle.write(genres if words else genres + " instrumental")
    with open(lyrics_file, "w", encoding="utf-8") as handle:
        handle.write(sections(words) if words else "[verse]\n\n[chorus]\n\n")

    common = [
        "--stage1_model", args.stage1, "--stage2_model", args.stage2, "--genre_txt", genre_file, "--lyrics_txt", lyrics_file,
        "--run_n_segments", "2", "--max_new_tokens", "3000", "--output_dir", output, "--cuda_idx", "0", "--seed", str(args.seed % (2 ** 32)),
        "--basic_model_config", os.path.join(args.xcodec, "final_ckpt", "config.yaml"),
        "--resume_path", os.path.join(args.xcodec, "final_ckpt", "ckpt_00360000.pth"),
        "--config_path", os.path.join(args.xcodec, "decoders", "config.yaml"),
        "--vocal_decoder_path", os.path.join(args.xcodec, "decoders", "decoder_131000.pth"),
        "--inst_decoder_path", os.path.join(args.xcodec, "decoders", "decoder_151000.pth"),
        # YuE-exllamav2 a644036 save_audio: with --rescale a stem or the mix is only scaled DOWN when its peak is over 0.99; without it the
        # samples are clamped at +-0.99 (clipping). Kept for that reason (music 5 measured the chain: it never lifts the level).
        "--rescale",
    ]
    if args.exl2:
        common += ["--stage1_use_exl2", "--stage2_use_exl2", "--stage1_cache_mode", "Q4", "--stage2_cache_mode", "Q8", "--stage2_cache_size", "32768"]
    else:
        common += ["--stage2_batch_size", "4"]
    # -s: no user site packages; the stage scripts import their neighbours, so their own folder stays first on the path. -u (and
    # PYTHONUNBUFFERED from the app): a stage's lines reach this script, and the app's log, as they are printed.
    python = [sys.executable, "-u", "-s", "-X", "utf8"]
    here = [os.path.abspath(__file__), "--child"]
    run_stage("stage 1 (%s)" % ("exllamav2" if args.exl2 else "16-bit"), python + here + ["1", os.path.join(yue, "infer_stage1.py")] + common, work)
    run_stage("stage 2", python + here + ["2", os.path.join(yue, "infer_stage2.py")] + common, work)
    run_stage("decoding", python + here + ["3", os.path.join(yue, "infer_postprocess.py")] + common, work)

    mixes = sorted(glob.glob(os.path.join(output, "*.mp3")), key=os.path.getmtime)
    if not mixes:
        fail("OUTPUT", "YuE wrote no mix")
    stage("writing the piece")
    import soundfile as sf

    audio, rate = sf.read(mixes[-1], dtype="float32", always_2d=True)
    # Music 5: no clipping at +-1 and no 16 bits; the app levels it (tmc_music.write_piece).
    write_piece(args.out, audio, rate, args.seconds)
    stage("done")


if __name__ == "__main__":
    try:
        if len(sys.argv) > 3 and sys.argv[1] == "--child":
            child(sys.argv[2], sys.argv[3], sys.argv[4:])
        else:
            main()
    except SystemExit:
        raise
    except Exception as error:  # noqa: BLE001 - every failure is reported in one line
        report(error)

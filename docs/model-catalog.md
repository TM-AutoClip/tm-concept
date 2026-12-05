# The repository's model catalog (`catalog/models.json`)

Since 0.1.26 a release that only adds models needs no app update: the app reads `catalog/models.json` of this repository from
`https://raw.githubusercontent.com/TM-AutoClip/tm-concept/main/catalog/models.json` (that exact address, HTTPS, no redirect to another
host) at most once a day, in the background after the main window opened, and keeps the last good copy in `<data folder>/catalog/`. At
the next start the kept copy is checked again and its models are added before anything reads the model lists. Nothing ever waits for the
network, and the start never fails because of the file.

## What it may hold

```json
{
  "schema": 1,
  "date": "2026-11-18",
  "minApp": "0.1.26",
  "providers": [
    { "provider": "openai", "id": "…", "name": "…", "capabilities": "Chat, Schema", "contextTokens": 400000, "maxOutputTokens": 128000,
      "efforts": ["low", "medium"], "inputUsd": 1.25, "outputUsd": 10, "cacheReadUsd": 0, "imageUsd": 0, "speechUsdPerMillionCharacters": 0,
      "retiresOn": "", "terms": "", "freeTier": false }
  ],
  "images": [
    { "engine": "sd-cpp", "id": "…", "name": "…", "family": "z-image", "steps": 8, "cfgScale": 1, "sampler": "euler", "scheduler": null,
      "flowShift": null, "maxPixels": 0, "negativePrompt": "", "license": "apache-2.0", "licenseUse": "Commercial", "licenseUrl": "",
      "tier": 6, "minSdCppBuild": 0,
      "files": [
        { "role": "Diffusion", "host": "huggingface.co", "repository": "owner/name", "commit": "<40 hex>", "path": "file.gguf",
          "sha256": "<64 hex>", "bytes": 123 }
      ] }
  ],
  "ollama": [
    { "tag": "name:exact-tag", "name": "…", "family": "name", "bytes": 123, "contextTokens": 8192, "trainedContextTokens": 262144,
      "kvBytesPerToken": 32768, "vision": true, "canThink": true, "license": "apache-2.0", "licenseUse": "Commercial", "licenseUrl": "",
      "sourceUrl": "https://ollama.com/library/name/tags", "manifestDigest": "sha256:<64 hex>" }
  ],
  "retired": [
    { "provider": "openai", "id": "…" }
  ]
}
```

- **providers**: models of cloud providers the app already has (a provider of the built-in catalog), only with capabilities and reasoning
  efforts that provider's built-in models have. Their prices are the fallback; `pricing/prices.json` still updates them.
  `terms` (0.1.95) names the provider's terms beyond the price by a code the app has a class for (today `nvidia-trial`: no photo of a
  person is ever sent to such a model); empty = the usual terms. `freeTier` marks a model offered free of charge (a free tier or a
  trial): what is sent to it may be used by the provider, so a photo of a person or a face is not sent to it by default (the user may
  send it anyway for one call, unless its terms forbid that). The built-in catalogs (`src/TMConcept.Providers/Catalogs/*.json`) have the
  same two fields. A built-in catalog may also have `accountModels` (0.1.96: `nvidia.json`; 0.1.97: `openrouter.json`): how a model the user's key
  lists (`GET /v1/models`) but the file does not describe is offered: `capabilities`, `terms`, `freeTier` (required: such a model has no
  known price, so only a free provider may have a template), `nameSuffix` and `skip` (parts of an id that mark a model which is not for
  chat: embedding, reranking, safety, picture models). Once a key's list was read, a built-in model of that provider missing from it is
  no longer offered (a saved choice of it is still found), unless the template says `addOnly` (0.1.97, OpenRouter): that list is the
  provider's free (`:free`) text models, read with the key from `GET /api/v1/models`, not what the key can reach, so it only adds models
  and every built-in model stays offered. A request to such a free model carries OpenRouter's fallback array (`models`) with only other
  models of that free list, so it never ends on a paid model.
- **retired** (0.1.95): models their providers retired, by provider (one the app knows) and id, built in or not. No list offers them
  any more, as for a model whose `retiresOn` date has come; a step whose saved model is retired says "removed, choose a new model" and
  never starts with another model in its place.
- **images**: local image models for stable-diffusion.cpp (`engine` must be `sd-cpp`) with a family, sampler and scheduler a built-in
  model uses, and only families a built-in model runs without extra sd-cli options (SD 3.5 and Qwen-Image 2.1 need theirs, so a model of
  those families comes with an app update). There is no field for command-line arguments. Every file: `host` `huggingface.co` (it is in
  the download allow-list), a 40-hex commit (never a branch), a path inside the repository, its SHA-256 and size; the download is checked
  against them like every built-in model. A model whose `minSdCppBuild` is newer than the oldest stable-diffusion.cpp build the apps pin
  (1043) is left out until an app update.
- **ollama**: models for the app's own Ollama copy, an exact tag (never `latest`) and `manifestDigest`: `sha256:` followed by the
  SHA-256 of the manifest Ollama's registry sends for the tag (`GET https://registry.ollama.ai/v2/library/<name>/manifests/<tag>` with
  `Accept: application/vnd.docker.distribution.manifest.v2+json`; the hash of that answer's body). Before the pull the app reads that
  manifest (a few kilobytes) and downloads nothing when its hash differs (the tag moved); Ollama checks every layer's SHA-256 itself, and
  after the pull the app checks that the model uses exactly the layers the pinned manifest names (Ollama writes its own copy of the
  manifest, so the local file's hash is not compared) and removes it when not.
- Ids are folder and path names: a cloud model id is never an address of its own (`https://…`, `x:y`; a colon only as OpenRouter's
  `:free`) and has no empty, `.` or `..` part; an image id, every file path part and both parts of an Ollama tag end in a letter or digit
  (Windows drops a trailing dot, so `z-image-turbo.` would be the built-in model's folder). Names show only visible characters (no control,
  direction or zero-width characters).
- Voices and the OCR model are code in the app (each voice is its own engine), so they are not in this file.
- Licences are required; a model whose licence is not free for commercial use needs `licenseUrl` and is asked about before its download,
  like a built-in one.

## What makes the app refuse the file

The whole file is refused (one line in the log; the built-in catalog and the last good copy stay) when it is not valid JSON, has a field
the app does not know, a `schema` other than 1, a `minApp` newer than the app, a bad date, an entry that is listed twice, or any entry that
breaks a rule above (an unknown provider, engine, family, sampler, capability or effort; a file without SHA-256 or size, on another host,
at a branch or with `..` in its path; an Ollama tag without a manifest digest; an id or name against the rules above; a terms code the
app has no class for; a retired model of an unknown provider; a null value). Entries whose id the app has built in are ignored: the
built-in catalog is the floor, the file can only add.

A model the file no longer lists stays in the kept copy while it is installed on that computer, so it keeps working and can be removed
from Settings → Storage.

## Changing it

Edit `catalog/models.json`, raise `date`, and run the tests: `RemoteCatalogTests.TheRepositorysOwnCatalogFileIsValid` reads the file with
the app's own checks. Read the SHA-256 and size of each Hugging Face file at its commit (the API's LFS values) and the Ollama manifest
digest from the registry (above; its `Docker-Content-Digest` header gives the same value), not from `ollama list`: that is the hash of
Ollama's local copy of the manifest.

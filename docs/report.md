# TokenVergisi report

Generated 2026-12-19 19:09 UTC with TokenVergisi 0.1.0. Corpus `tr-en`: 100 pairs, 850 Turkish words / 1222 English words.

## Token tax per tokenizer

| Tokenizer | TR tokens | EN tokens | TR/EN ratio | Token tax | Median pair ratio | P90 pair ratio | TR tokens/word | EN tokens/word | TR chars/token | EN chars/token |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `o200k_base` | 1932 | 1367 | 1.41 | +41% | 1.40 | 1.91 | 2.27 | 1.12 | 3.47 | 5.12 |
| `cl100k_base` | 2639 | 1371 | 1.92 | +92% | 1.89 | 2.65 | 3.10 | 1.12 | 2.54 | 5.10 |
| `r50k_base` | 3437 | 1390 | 2.47 | +147% | 2.40 | 3.37 | 4.04 | 1.14 | 1.95 | 5.03 |
| `mistral_tekken_v3` | 2168 | 1382 | 1.57 | +57% | 1.55 | 2.08 | 2.55 | 1.13 | 3.10 | 5.06 |
| `mistral_sp_v1` | 3371 | 1444 | 2.33 | +133% | 2.32 | 3.17 | 3.97 | 1.18 | 1.99 | 4.84 |

What each tokenizer stands for:

- `o200k_base`: GPT-4o, GPT-4o mini, GPT-4.1, o1/o3/o4-mini family (exact for these, per tiktoken's model map)
- `cl100k_base`: GPT-4, GPT-3.5-turbo, text-embedding-3-* (exact)
- `r50k_base`: GPT-3 era / GPT-2 vocabulary; included as a legacy baseline
- `mistral_tekken_v3`: Mistral NeMo / Pixtral era models; newer Mistral releases may use later Tekken revisions
- `mistral_sp_v1`: Mistral 7B v0.1 / Mixtral 8x7B v0.1; also a rough stand-in for 32k SentencePiece vocabularies such as Llama 2

## Ratio by category

| Tokenizer | ai | everyday | software |
|---|---:|---:|---:|
| `o200k_base` | 1.48 | 1.21 | 1.52 |
| `cl100k_base` | 2.07 | 1.61 | 2.05 |
| `r50k_base` | 2.68 | 1.99 | 2.69 |
| `mistral_tekken_v3` | 1.63 | 1.35 | 1.70 |
| `mistral_sp_v1` | 2.51 | 1.87 | 2.56 |

## Turkish-specific breakdown

| Tokenizer | Tokens | ASCII-folded tokens | Change | Tokens/word (words with ç ğ ı ö ş ü) | Tokens/word (other words) |
|---|---:|---:|---:|---:|---:|
| `o200k_base` | 1932 | 2037 | +5.4% | 2.46 | 1.78 |
| `cl100k_base` | 2639 | 2438 | -7.6% | 3.61 | 2.28 |
| `r50k_base` | 3437 | 2769 | -19.4% | 5.04 | 2.70 |
| `mistral_tekken_v3` | 2168 | 2241 | +3.4% | 2.78 | 1.98 |
| `mistral_sp_v1` | 3371 | 2768 | -17.9% | 5.81 | 3.71 |

Extra tokens per word caused by each letter (word measured as-is vs ASCII-folded):

| Tokenizer | ç | ğ | ı | ö | ş | ü | İ |
|---|---:|---:|---:|---:|---:|---:|---:|
| `o200k_base` | -0.56 | -0.19 | -0.24 | -0.10 | -0.25 | -0.23 | 0.00 |
| `cl100k_base` | +0.22 | +0.67 | +0.49 | +0.76 | +0.81 | +0.77 | +0.33 |
| `r50k_base` | +1.78 | +1.78 | +1.77 | +1.81 | +2.18 | +1.80 | +1.33 |
| `mistral_tekken_v3` | -0.66 | -0.08 | -0.14 | -0.10 | -0.15 | -0.12 | -0.33 |
| `mistral_sp_v1` | +1.41 | +1.69 | +1.62 | +0.93 | +1.88 | +1.37 | +1.00 |

Suffix ladders (tokens for each form, measured with a leading space):

**`o200k_base`**

- house → from our houses: ev (1) → evler (2) → evlerimiz (3) → evlerimizden (4) → evlerimizdekiler (5); +1.00 tokens per step
- software → from our developers: yazılım (2) → yazılımcı (4) → yazılımcılar (4) → yazılımcılarımız (5) → yazılımcılarımızdan (6); +1.00 tokens per step
- model → from our models: model (1) → modeller (1) → modellerimiz (2) → modellerimizden (3) → modellerimizdeki (4); +0.75 tokens per step
- run → runnability: çalıştır (2) → çalıştırıl (3) → çalıştırılabil (4) → çalıştırılabilir (4) → çalıştırılabilirlik (5); +0.75 tokens per step
- change → the ones we could not change: değiştir (2) → değiştirdik (3) → değiştiremedik (4) → değiştiremediklerimiz (5) → değiştiremediklerimizden (6); +1.00 tokens per step
- test → was it not tested?: test (1) → testler (2) → test edil (2) → test edilmedi (3) → test edilmedi mi (4); +0.75 tokens per step

**`cl100k_base`**

- house → from our houses: ev (1) → evler (2) → evlerimiz (4) → evlerimizden (5) → evlerimizdekiler (6); +1.25 tokens per step
- software → from our developers: yazılım (3) → yazılımcı (4) → yazılımcılar (5) → yazılımcılarımız (7) → yazılımcılarımızdan (8); +1.25 tokens per step
- model → from our models: model (1) → modeller (2) → modellerimiz (4) → modellerimizden (5) → modellerimizdeki (6); +1.25 tokens per step
- run → runnability: çalıştır (3) → çalıştırıl (4) → çalıştırılabil (5) → çalıştırılabilir (5) → çalıştırılabilirlik (6); +0.75 tokens per step
- change → the ones we could not change: değiştir (3) → değiştirdik (5) → değiştiremedik (6) → değiştiremediklerimiz (9) → değiştiremediklerimizden (10); +1.75 tokens per step
- test → was it not tested?: test (1) → testler (2) → test edil (3) → test edilmedi (4) → test edilmedi mi (5); +1.00 tokens per step

**`r50k_base`**

- house → from our houses: ev (1) → evler (2) → evlerimiz (4) → evlerimizden (5) → evlerimizdekiler (7); +1.50 tokens per step
- software → from our developers: yazılım (6) → yazılımcı (7) → yazılımcılar (8) → yazılımcılarımız (12) → yazılımcılarımızdan (13); +1.75 tokens per step
- model → from our models: model (1) → modeller (2) → modellerimiz (4) → modellerimizden (5) → modellerimizdeki (6); +1.25 tokens per step
- run → runnability: çalıştır (8) → çalıştırıl (10) → çalıştırılabil (11) → çalıştırılabilir (12) → çalıştırılabilirlik (13); +1.25 tokens per step
- change → the ones we could not change: değiştir (6) → değiştirdik (7) → değiştiremedik (8) → değiştiremediklerimiz (11) → değiştiremediklerimizden (12); +1.50 tokens per step
- test → was it not tested?: test (1) → testler (2) → test edil (3) → test edilmedi (4) → test edilmedi mi (5); +1.00 tokens per step

**`mistral_tekken_v3`**

- house → from our houses: ev (1) → evler (2) → evlerimiz (4) → evlerimizden (5) → evlerimizdekiler (6); +1.25 tokens per step
- software → from our developers: yazılım (3) → yazılımcı (3) → yazılımcılar (5) → yazılımcılarımız (6) → yazılımcılarımızdan (8); +1.25 tokens per step
- model → from our models: model (1) → modeller (2) → modellerimiz (4) → modellerimizden (5) → modellerimizdeki (5); +1.00 tokens per step
- run → runnability: çalıştır (2) → çalıştırıl (3) → çalıştırılabil (4) → çalıştırılabilir (4) → çalıştırılabilirlik (6); +1.00 tokens per step
- change → the ones we could not change: değiştir (2) → değiştirdik (4) → değiştiremedik (5) → değiştiremediklerimiz (8) → değiştiremediklerimizden (9); +1.75 tokens per step
- test → was it not tested?: test (1) → testler (2) → test edil (2) → test edilmedi (3) → test edilmedi mi (4); +0.75 tokens per step

**`mistral_sp_v1`**

- house → from our houses: ev (2) → evler (3) → evlerimiz (5) → evlerimizden (6) → evlerimizdekiler (8); +1.50 tokens per step
- software → from our developers: yazılım (7) → yazılımcı (8) → yazılımcılar (9) → yazılımcılarımız (13) → yazılımcılarımızdan (14); +1.75 tokens per step
- model → from our models: model (2) → modeller (3) → modellerimiz (5) → modellerimizden (6) → modellerimizdeki (7); +1.25 tokens per step
- run → runnability: çalıştır (8) → çalıştırıl (10) → çalıştırılabil (11) → çalıştırılabilir (12) → çalıştırılabilirlik (13); +1.25 tokens per step
- change → the ones we could not change: değiştir (7) → değiştirdik (8) → değiştiremedik (9) → değiştiremediklerimiz (12) → değiştiremediklerimizden (13); +1.50 tokens per step
- test → was it not tested?: test (2) → testler (3) → test edil (4) → test edilmedi (5) → test edilmedi mi (6); +1.00 tokens per step

## Estimated input cost (EXAMPLE prices, verify before use)

| Model | Tokenizer | $/1M input tokens | Price last checked | $ per 1M TR words | $ per 1M EN words | Surcharge for TR version of 1M EN words of content |
|---|---|---:|---|---:|---:|---:|
| gpt-4o *(example)* | `o200k_base` | 2.50 | 2025-04-14 | 5.68 | 2.80 | 1.16 |
| gpt-4o-mini *(example)* | `o200k_base` | 0.15 | 2025-04-14 | 0.34 | 0.17 | 0.07 |
| gpt-4.1 *(example)* | `o200k_base` | 2.00 | 2025-04-14 | 4.55 | 2.24 | 0.92 |
| gpt-4-turbo *(example)* | `cl100k_base` | 10.00 | 2025-04-14 | 31.05 | 11.22 | 10.38 |
| my-model (edit me) *(example)* | `mistral_tekken_v3` | 1.00 | never | 2.55 | 1.13 | 0.64 |

## Prompt diet (measured on the sample prompts)

| Tokenizer | Technique | Samples | Tokens before | Tokens after | Saving |
|---|---|---:|---:|---:|---:|
| `cl100k_base` | en-instructions | 5 | 836 | 315 | 62.3% |
| `cl100k_base` | concise-tr | 6 | 938 | 422 | 55.0% |
| `cl100k_base` | auto-filler | 6 | 938 | 849 | 9.5% |
| `cl100k_base` | consistent-terms | 1 | 102 | 95 | 6.9% |
| `mistral_sp_v1` | en-instructions | 5 | 1082 | 363 | 66.5% |
| `mistral_sp_v1` | concise-tr | 6 | 1212 | 530 | 56.3% |
| `mistral_sp_v1` | auto-filler | 6 | 1212 | 1104 | 8.9% |
| `mistral_sp_v1` | consistent-terms | 1 | 130 | 123 | 5.4% |
| `mistral_tekken_v3` | en-instructions | 5 | 700 | 295 | 57.9% |
| `mistral_tekken_v3` | concise-tr | 6 | 787 | 362 | 54.0% |
| `mistral_tekken_v3` | auto-filler | 6 | 787 | 713 | 9.4% |
| `mistral_tekken_v3` | consistent-terms | 1 | 87 | 81 | 6.9% |
| `o200k_base` | en-instructions | 5 | 594 | 279 | 53.0% |
| `o200k_base` | concise-tr | 6 | 669 | 335 | 49.9% |
| `o200k_base` | auto-filler | 6 | 669 | 615 | 8.1% |
| `o200k_base` | consistent-terms | 1 | 75 | 70 | 6.7% |
| `r50k_base` | en-instructions | 5 | 1090 | 361 | 66.9% |
| `r50k_base` | concise-tr | 6 | 1223 | 535 | 56.3% |
| `r50k_base` | auto-filler | 6 | 1223 | 1115 | 8.8% |
| `r50k_base` | consistent-terms | 1 | 133 | 124 | 6.8% |

- `o200k_base`: on the 5 samples that have both variants, English instructions used 279 tokens vs 305 for concise Turkish (8.5% fewer).
- `cl100k_base`: on the 5 samples that have both variants, English instructions used 315 tokens vs 387 for concise Turkish (18.6% fewer).
- `r50k_base`: on the 5 samples that have both variants, English instructions used 361 tokens vs 489 for concise Turkish (26.2% fewer).
- `mistral_tekken_v3`: on the 5 samples that have both variants, English instructions used 295 tokens vs 332 for concise Turkish (11.1% fewer).
- `mistral_sp_v1`: on the 5 samples that have both variants, English instructions used 363 tokens vs 485 for concise Turkish (25.2% fewer).


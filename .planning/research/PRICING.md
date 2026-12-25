# Pricing Research: Resume Constructor

**Domain:** Multi-user resume and CV builder SaaS with AI, for job seekers in the EU, the UK, the US and Canada
**Researched:** 2026-12-25 (every page was read on this date, unless a row says otherwise)
**Overall confidence:** MEDIUM
**Scope:** Market, monetization and pricing only. Stack, features, architecture and pitfalls are in the other
research files.

This is research for a business decision. It is not financial, tax or legal advice.

How to read the evidence labels in this file:

- **A** — read today on the vendor's own pricing or help page.
- **B** — the vendor's pricing page could not be read (blocked, timed out, or rendered by script). The figure
  comes from another page of the same vendor, or from a search snippet of the vendor's page.
- **C** — third-party sources only. Treat as **unverified**.

Pages were read from an EU network location. Vendors that localize prices showed EUR. USD and GBP are given only
where a page showed them.

---

## Summary and recommendation

**What the market does.** All 14 products looked at sell an auto-renewing subscription. At least 11 of 14 sell a
quarterly plan, usually as the best deal. Monthly prices cluster at about 22 to 29 (USD or EUR) for resume builders and
at about 40 to 50 USD for job-search suites and scanners. FlowCV is the low-price outlier at 5 EUR a month,
billed yearly. Three products sell weekly plans. Two sell a cheap paid trial that renews every 4 weeks at about
25 (Resume.io, read today; Zety, unverified). One sells a lifetime plan (Rezi, 149 USD). One sells a one-time pass that does not renew (Novoresume).

**What users and regulators dislike.** The loudest complaints in this category are about a trial of 2 to 3 that
renews at about 25 every 4 weeks, and about a paywall that the user meets only at download, after the work is
done. The EU has required an online withdrawal function since 19 June 2026. The UK subscription regime
(reminder notices, cooling-off, easy exit) is expected in spring 2027. The US "click-to-cancel" rule was
vacated in July 2025, but the FTC and the states still act against renewal traps.

**How job seekers buy.** The need lasts weeks or months. The median duration of unemployment in the US was
12.2 weeks in November 2026 (BLS; it counts spells still in progress). Huntr's users who logged a first offer in Q3 2026 took a median of 102 days. A
customer pays for one to three months and then leaves because the product worked. Churn is built in.

**What AI costs.** With a mid-tier model (Claude Sonnet 5.6 or gpt-6.2-sol, 2 USD in and 10 USD out per million
tokens) one tailoring run costs about 0.07 USD and a typical active month costs about 2 USD per paying user.
With a small model (Claude Haiku 5.5 or gpt-6-luna) the same month costs about 0.11 USD. AI cost is real but
small against a price of 15 to 20. A monthly allowance of about 120 credits holds a full job-search month at a
margin above 70 percent, even if every credit is used on the mid-tier model.

**Recommendation: Option 2, the "Search Pass".** A free tier that already shows "one library, many resumes",
and one paid level sold as a pass for 30 or 90 days that does not renew unless the user opts in. The pass
includes an AI allowance of 120 credits per 30 days. Credit top-ups cover heavy users. Illustrative prices:
19 for 30 days and 39 for 90 days (USD before tax; EUR and GBP tax-inclusive at 19 / 39 and 16 / 33).

**Why.** It matches how job seekers buy. It avoids the category's worst complaint and most of the renewal
rules. It is the simplest model to build and to emulate (no renewals, no failed-payment recovery, no
proration). A 90-day pass collects about what a monthly subscription would collect from a typical customer
anyway.

**Keep free:** the whole library, three resumes (so a position resume and two job resumes derived from it), the
composer with live preview, PDF export with no watermark, three releases, the application log, and a one-time
AI trial of 10 credits (one import, one tailoring run and a few small actions).

**Confidence in the recommendation:** MEDIUM for the price range and the free tier, LOW to MEDIUM for "pass
over subscription". The payment emulation can settle the second point before real payments exist.

---

## Competitor pricing

All rows were read on **2026-12-25**. Prices are as shown on the page; tax treatment is noted only where the
page states it.

### Main table

| Product | Pricing model | Price points | Free tier | Behind the paywall | AI limit | Source (read 2026-12-25) | Evidence |
|---|---|---|---|---|---|---|---|
| **Teal** | Free + Teal+ subscription: weekly, monthly, quarterly. 7-day free trial of Teal+ (per Jobscan's blog). | 13 USD / week; 29 USD / month; 79 USD / quarter. A yearly 179 USD option is reported by one third party only (unverified). | Unlimited resumes and job tracking; basic templates; top 5 keyword matches; a one-time, non-renewing pool of AI uses (5 bullet generations, 2 summaries, 2 cover letters). | Unlimited AI (bullets, summaries, cover letters), full template library, advanced keyword matching. | Free: one-time pool. Teal+: "unlimited". | https://www.tealhq.com/pricing (HTTP 403, not read); https://help.tealhq.com/en/articles/9530153-teal-vs-teal (HTTP 403; search snippet only); https://www.jobscan.co/blog/jobscan-vs-teal/ (competitor's blog, dated 2026-03-09); https://frontdeskreview.com/software/resume-builders/teal/ | B |
| **Rezi** | Free + subscription (monthly, quarterly) + lifetime one-time payment. | 29 USD / month; 57 USD / quarter (19 / month); 149 USD lifetime. | 1 resume; 3 PDF downloads; 1 template; 1 AI interview; partial score and partial keyword targeting; no cover letters. | Unlimited resumes and PDF downloads; DOCX export; cover letters; full score and keyword targeting; all templates; monthly expert review (Pro only). | Paid: "unlimited" AI. No credits stated. | https://www.rezi.ai/pricing | A |
| **Resume.io** | Free + paid 7-day trial that renews every 4 weeks + quarterly subscription. | EUR page: 2.95 EUR trial, then 24.95 EUR every 4 weeks; 49.95 EUR / quarter. UK page: 2.95 GBP trial, then 20.95 GBP every 4 weeks; 49.95 GBP / quarter. USD not shown from this location. | 1 resume and 1 cover letter; download as TXT only. | PDF download; unlimited resumes and cover letters; premium templates. 7-day money-back guarantee. | Not stated on the pricing page. | https://resume.io/pricing ; https://resume.io/uk/pricing.html | A |
| **Zety** | Paid 14-day trial that renews every 4 weeks + yearly plan. | 1.95 USD for 14 days, then 25.95 USD every 4 weeks; 71.40 USD / year. **Unverified** (Zety's pages timed out three times). | Building is free; downloading PDF or Word needs a paid plan (third party). | Download as PDF or DOCX. | Not found. | https://zety.com/pricing (timeout, not read); https://zety.com/help-center/billing (timeout, not read); https://frontdeskreview.com/software/resume-builders/zety/ (its own check dated 2026-09-03) | C |
| **Kickresume** | Free + Premium subscription: monthly, quarterly, yearly. 14-day money-back guarantee. | 24 EUR / month; 54 EUR / quarter (18 / month); 96 EUR / year (8 / month). USD and GBP not shown. | Unlimited resumes, cover letters and downloads; 4 basic resume templates; 2 fonts; limited colours. | 40+ templates; AI writer; ATS resume checker; LinkedIn and PDF import; multi-language support; 26 fonts. | Not stated. | https://www.kickresume.com/en/pricing/ | A |
| **Enhancv** | Free plan that is valid for 7 days + Pro subscription: monthly, quarterly, semiannual. | The page shows only "starting from 16.50 USD" (period not stated). Third parties report 24.99 / month, 49.97 / quarter, 79.94 / half-year; one reports a rise to 39 / month. **Unverified and conflicting.** | Valid 7 days; all templates; basic sections; max 12 section items; Enhancv branding. | No branding; unlimited section items; Pro sections; ATS check; real-time content suggestions; up to 300 documents. | Not stated. | https://enhancv.com/pricing/ ; http://help.enhancv.com/en/articles/1245494-do-i-save-with-a-quarterly-or-semiannual-plan ; https://frontdeskreview.com/software/resume-builders/enhancv | A for the structure, C for the prices |
| **Novoresume** | Free + Pro Subscription (monthly, quarterly, yearly, auto-renews) + **Pro Pass** (one payment for one month, does not renew). 14-day refund on the first upgrade. VAT is calculated at checkout. | Price cards were not rendered. Search snippets of Novoresume's own pages give 21.99 / 39.99 / 139.99 USD (month / quarter / year) and, on the GB page, 23.99 / 49.99 / 199.99 USD. **Unverified.** | 1 resume, 1 page; 8 templates; 3 fonts; fixed layout; Novoresume branding on the PDF; ATS checker. | All templates; custom layout; cover letter builder; no branding; up to 144 documents. | Free: 2 AI credits / month. Pro Subscription: 40 / month. Pro Pass: 10. | https://novoresume.com/pricing ; https://novoresume.com/page/pricing | A for the structure and AI credits, B for the prices |
| **FlowCV** | Free + Pro subscription: monthly, quarterly, yearly. | Pro: 5 EUR / month, billed 60 EUR yearly. The monthly and quarterly prices were not rendered. Third parties also list a Basic plan from 3 USD / month billed yearly (unverified). | 1 resume and 1 cover letter; unlimited PDF downloads; no watermark; all templates; full design customization; 3 content imports. | Unlimited resumes, cover letters and imports; job tracker; AI writing and translation tools. | Not stated. | https://flowcv.com/pricing | A (yearly price only) |
| **Jobscan** | Free + Premium subscription: monthly, quarterly. 7-day Premium trial. No yearly plan. | 49.95 USD / month; 89.95 USD / quarter (29.98 / month). From search snippets of Jobscan's own blog posts and third parties; the plan page is rendered by script. | 5 scans a month; resume builder with unlimited downloads. | Unlimited scans; AI optimization; LinkedIn optimization. | Free: 5 scans / month. | https://app.jobscan.co/plan (empty when fetched); https://www.jobscan.co/blog/jobscan-vs-rezi/ (dated 2026-06-18); https://www.jobscan.co/blog/jobscan-vs-teal/ | B |
| **Huntr** | Free + Pro subscription: monthly, quarterly, half-yearly. | 40 USD / month; 90 USD / quarter (30 / month); 160 USD / 6 months (26.66 / month). | Unlimited base resumes; free PDF export; all templates; 2 job-tailored resumes; 2 application packets; 100 tracked jobs; a "small number" of AI credits. | Unlimited AI (resume generation, tailoring, review, cover letters); unlimited tailored resumes and tracking; advanced matching and scoring. | Free: small, number not stated. Pro: "unlimited". | https://huntr.co/pricing | A |
| **Resume Worded** | Free score + Pro subscription: monthly, quarterly, yearly (one payment). Sold through Paddle. | 49 USD / month; 99 USD / quarter (33 / month); 229 USD / year (19 / month). USD only. | Resume score; a sample of the feedback; previews of the AI tools. | Full line-by-line report; targeted resume; LinkedIn review; AutoFix; templates. | Pro: 500 "Magic Write" credits / month; 2 cover letters every 30 days. | https://resumeworded.com/get-pro?currency=USD | A |
| **Careerflow** | Free + Premium and Premium Plus subscriptions: weekly, monthly, quarterly, yearly. | Premium: 8.99 USD / week; 23.99 / month; 54.99 / quarter; 172.99 / year. Premium Plus: 19.99 / week; 44.99 / month; 119.99 / quarter; 299.99 / year. | 1 resume with basic features; limited tracker, autofill and storage; skill-gap score only; no AI writers. | Unlimited AI resumes, ATS optimizer, bullet and summary writer, cover letters; keyword analyzer. Premium Plus adds AI mock interviews. | Paid: "unlimited". No number stated. | https://www.careerflow.ai/pricing-page | A |
| **Simplify** | Free + Simplify+ subscription: weekly, monthly, 3 months. Some new subscribers get a 3-day trial for 2.97 USD. Sales tax may be added at checkout. Payments are non-refundable (third-party summary of the refund policy). | 19.99 USD / week; 39.99 / month; 89.99 / 3 months. | Autofill; manual resume builder with export; tracker; one uploaded resume. | AI resume generation, tailoring and feedback; AI cover letters and answers; several uploaded resumes; Autopilot. | Simplify+: AI "subject to fair use"; Autopilot 100 credits / week, no rollover. | https://help.simplify.jobs/articles/5623502-whats-included-in-simplify-features-and-pricing ; https://academy.techpresso.co/reviews/is-simplify-plus-worth-it | A |

### Others that matter

| Product | Why it matters | What was verified |
|---|---|---|
| MyPerfectResume, LiveCareer and similar "trial then every 4 weeks" builders | Same model as Zety and Resume.io. A large share of the category's complaints. | Pricing page timed out. Complaint pages report a 1.95 USD charge followed by 23.95 USD (https://www.complaintsboard.com/my-perfect-resume-b101103). **Unverified.** |
| General AI chat assistants | A free substitute for "improve this bullet" and "tailor this resume". They do not keep a library, releases or an ATS-first DOCX. | Not priced here. This is the reason AI alone is a weak paywall, and the reason the library and versioning must carry value. |

---

## Patterns and practices to avoid

### Which models dominate

| Pattern | Count (of 14) | Examples |
|---|---|---|
| Auto-renewing subscription | 14 | All |
| Quarterly plan, usually the "best value" | at least 11 | Teal, Rezi, Resume.io, Kickresume, Novoresume, Jobscan, Huntr, Resume Worded, Careerflow, Simplify, Enhancv |
| Yearly plan | 6 | Kickresume, FlowCV, Resume Worded, Careerflow, Novoresume, Zety (C) |
| Weekly plan | 3 | Teal (13 USD), Careerflow (8.99 USD), Simplify (19.99 USD) |
| Paid trial that renews at a much higher price | 2, plus 1 partial | Resume.io, Zety (C); Simplify's 3-day trial for some users |
| One-time pass, no renewal | 1 | Novoresume Pro Pass |
| Lifetime plan | 1 | Rezi (149 USD) |
| Pure pay-per-use credits | 0 | None found |

No product in the set sells AI by credits alone. Credits appear only as a limit inside a plan.

### Typical free-tier limits

| Limit type | What competitors do |
|---|---|
| Number of resumes | 1 (Rezi, Resume.io, FlowCV, Novoresume, Careerflow) or unlimited (Teal, Huntr, Kickresume) |
| Download | TXT only (Resume.io); no download (Zety, C); 3 PDF downloads (Rezi); unlimited PDF (FlowCV, Kickresume, Huntr) |
| Branding on the PDF | Enhancv, Novoresume |
| Templates | 1 (Rezi), 4 (Kickresume), 8 (Novoresume), all (FlowCV, Enhancv, Huntr) |
| DOCX | Paid at Rezi. Not offered or not stated by most others. |
| Cover letters | Paid at Rezi, Novoresume, Huntr, Careerflow. 1 free at FlowCV and Resume.io. |
| Tailored resumes | 2 free at Huntr |
| Match scans | 5 a month free at Jobscan; top 5 keywords at Teal |
| Time | Enhancv's free plan lasts 7 days |

### How AI is limited

| Approach | Who | Note |
|---|---|---|
| "Unlimited" on the paid plan | Rezi, Teal (B), Huntr, Careerflow | Usually backed by fair use and a small, cheap model. Risky for a solo owner. |
| Monthly credit allowance | Novoresume (40 / month; 10 in the pass), Resume Worded (500 Magic Write credits; 2 cover letters per 30 days) | Clear and capped. |
| One-time free pool | Teal (5 bullets, 2 summaries, 2 cover letters), Huntr ("small number"), Rezi (1 AI interview) | Lets the user taste AI once. |
| Small monthly free allowance | Novoresume (2 credits / month) | |
| Fair use | Simplify+ | |

### Practices that draw complaints or regulatory action

| Practice | Evidence | Rule or risk |
|---|---|---|
| A cheap trial that renews at a high price, every 4 weeks instead of monthly (13 charges a year) | Resume.io: 2.95 EUR, then 24.95 EUR every 4 weeks (A). Zety: 1.95 USD, then 25.95 USD every 4 weeks (C). Trustpilot and complaint sites show users surprised by the renewal (https://www.trustpilot.com/review/resume.io ; https://www.sikayetvar.com/en/zety-us). These complaints are self-selected. | FTC Act section 5 and ROSCA in the US; state auto-renewal laws (for example California). The FTC took 8.5 million USD from Care.com in 2024 over renewal and cancellation practices (https://www.ftc.gov/news-events/news/press-releases/2024/08/ftc-takes-action-against-carecom-deceiving-caregivers-about-wages-availability-jobs-its-site). |
| A paywall met only at download | Resume.io free plan downloads TXT only (A). Zety needs a paid plan to download (C). Reviews call the "free builder" claim misleading. | Misleading-practice rules in the EU and the UK. Also the main source of bad reviews. |
| Weekly plans | Teal 13 USD a week is about 56 USD a month. Simplify 19.99 USD a week is about 87 USD a month. | Legal, but it reads as a trap when the user forgets to cancel. |
| Hard cancellation | The FTC's "click-to-cancel" rule was vacated by the Eighth Circuit on 8 July 2025 for a procedural reason (https://www.dlapiper.com/en/insights/publications/2025/07/ftcs-click-to-cancel-rule-voided). The FTC still enforces under existing law. | **EU:** an online withdrawal function is required for online contracts with a withdrawal right since 19 June 2026; national start dates differ slightly (Directive (EU) 2023/2673; https://www.hoganlovells.com/en/publications/eu-consumer-protection-law-update-new-mandatory-withdrawal-button-what-online-traders-need-to-know). **UK:** the DMCC Act subscription regime (reminder notices, 14-day cooling-off, easy exit) is expected in spring 2027 (https://www.reedsmith.com/articles/dmcc-subscription-rules-delayed-to-spring-2027-key-takeaways-from-the-consultation-response/); one source says January 2027 (unverified). |
| "Unlimited AI" | Rezi, Huntr, Careerflow | No rule against it. The cost risk sits with the seller, and a quiet throttle breaks the promise. |
| No refunds | Simplify (third-party summary) | Conflicts with the 14-day withdrawal right in the EU and the UK unless the consumer gives the consent the law asks for. Check with a lawyer before launch. |

**Rules this product should adopt** (they cost little and they are a selling point in this category):

1. No trial that turns into a paid plan by itself.
2. Billing periods are calendar months or a fixed number of days, never "every 4 weeks".
3. Every limit and every paid feature is visible before the user starts work, not at download.
4. Cancel, or switch off renewal, in two clicks in the account page. Add the EU withdrawal function.
5. Nothing the user made is deleted or locked when a paid period ends. Released files stay downloadable.
6. AI is sold with a stated allowance, not as "unlimited".

---

## How job seekers buy

| Fact | Figure | Source |
|---|---|---|
| Median duration of unemployment, US, seasonally adjusted, November 2026 | 12.2 weeks (9.8 weeks a year before) | https://www.bls.gov/news.release/empsit.t12.htm |
| Share unemployed less than 5 weeks / 5 to 14 / 15 to 26 / 27 and more | 27.9% / 27.2% / 16.9% / 28.0% | Same |
| Median days to a first offer, Huntr users, Q3 2026 (667 users who logged an offer) | 102 days (91 in Q2 2026, 78 in Q3 2025) | https://huntr.co/research/job-search-trends-q3-2026 |
| Applications per week, Huntr users | 2.5 in a usual week, 17.5 in the busiest weeks | Same |
| Applications before a first offer | 65% got it within 50 applications | Same |
| Tailoring habit (survey of 329) | 64% tailor for most or every application | Same |

Huntr's data describes Huntr's own users, not all job seekers. No source was found for people who search while
employed; they likely search longer and less intensely (assumption).

**What this means:**

- **The paying life is short.** Expect one to three paid months per customer. A customer who leaves after two
  months is a success, not a failure. Monthly churn of 30 to 50 percent would be normal here (an estimate from
  the durations above, not a published benchmark).
- **Monthly subscription.** Low first price, but most customers pay once or twice. The renewal that the
  customer forgot is where the complaints come from.
- **Quarterly plan.** It fits the median search (about 12 weeks) and collects three months up front. Its weak
  point is the automatic renewal in month four, when most customers are done. That is why 11 competitors sell
  it, and also why it draws refund requests.
- **One-time pass (30 or 90 days).** The same cash as a quarterly plan, with no renewal to forget. The cost is
  that long searches need a second purchase. The re-purchase rate becomes the key number.
- **Weekly plan.** It serves a burst of applications, at a monthly cost two to three times higher. Do not
  offer it.
- **Yearly plan.** It does not fit the need. Competitors use it mainly to show a low per-month number. Skip it
  at launch.
- **Demand per month.** At 2.5 to 17.5 applications a week, a user needs roughly 10 to 70 tailoring runs a
  month. The AI allowance must cover the low and middle of that range, and top-ups the high end.
- **Winning the customer back.** The library and the releases stay useful between searches. Keeping them alive
  on the free tier is the cheapest way to get the next purchase in two or three years.

---

## AI unit cost

### Prices used

Official list prices, read 2026-12-25, in USD per million tokens.

| Provider | Model | Input | Cached input (read) | Output | Source |
|---|---|---|---|---|---|
| Anthropic | Claude Haiku 5.5 (prompts up to 100,000 tokens) | 0.10 | 0.01 | 0.50 | https://platform.claude.com/docs/en/about-claude/pricing |
| Anthropic | Claude Sonnet 5.6 | 2.00 | 0.10 | 10.00 | Same |
| Anthropic | Claude Opus 5.6 | 4.00 | 0.20 | 20.00 | Same |
| OpenAI | gpt-6-luna | 0.10 | 0.01 | 0.50 | https://developers.openai.com/api/docs/pricing |
| OpenAI | gpt-6.1-terra | 1.00 | 0.05 | 5.00 | Same |
| OpenAI | gpt-6.2-sol | 2.00 | 0.10 | 10.00 | Same |
| Google | Gemini 3.5 Flash-Lite | 0.30 | 0.03 | 2.50 | https://aistudio.google.com/docs/pricing |
| Google | Gemini 3.8 Flash | 0.75 until 2026-12-31, then 1.50 | 0.075, then 0.15 | 3.75, then 7.50 | Same |
| Google | Gemini 3.1 Pro Preview (prompts up to 200,000 tokens) | 2.00 | 0.20 | 12.00 | Same |

Notes that change the numbers:

- Reasoning ("thinking") tokens are billed as output. The estimates below include them.
- Anthropic's cache write costs 1.25 times the input price (5-minute cache). Batch processing is 50 percent
  cheaper at all three providers, but it is not interactive, so it is not used below.
- Anthropic states that its current tokenizer produces about 30 percent more tokens for the same text than its
  older one. The token counts below allow for that.
- Gemini 3.8 Flash doubles in price on 1 January 2027. The tables use the 2027 price.

### Token assumptions

These are estimates, not measurements. A mid-career user is assumed: a library of about 2,500 words sent as
structured data (6,000 tokens), a job posting of 1,500 tokens, a resume of 1,500 tokens, and system
instructions with an output schema of 2,000 to 2,500 tokens.

| Action | Input tokens | Output tokens (with reasoning) | What is in it |
|---|---|---|---|
| Tailor to a posting | 12,000 | 4,800 | Two calls: read the posting and extract keywords; select and reword library items and list uncovered keywords |
| Resume for a target position | 9,000 | 3,500 | Select and order library items |
| Wording review of a whole resume | 4,000 | 3,500 | Proposals for about 20 bullets and the summary |
| Import a resume (PDF or DOCX) | 8,500 | 5,000 | Two pages in, structured library entries out |
| Interview session, 20 turns, no caching | 230,000 | 10,000 | The library and the growing history are sent again on every turn |
| Interview session, 20 turns, with prompt caching | 10,000 new + 200,000 cache reads + 30,000 cache writes | 10,000 | Same session, stable prefix cached |
| Match score | 4,500 | 1,000 | |
| Cover letter draft | 4,500 | 1,500 | |

### Cost per action (USD)

| Action | Small tier: Claude Haiku 5.5 or gpt-6-luna | Mid tier: Claude Sonnet 5.6 or gpt-6.2-sol | Top tier: Claude Opus 5.6 | Gemini 3.8 Flash (2027 price) |
|---|---|---|---|---|
| Tailor to a posting | 0.004 | 0.072 | 0.144 | 0.054 |
| Resume for a target position | 0.003 | 0.053 | 0.106 | 0.040 |
| Wording review | 0.002 | 0.043 | 0.086 | 0.032 |
| Import a resume | 0.003 | 0.067 | 0.134 | 0.050 |
| Interview session, no caching | 0.028 | 0.560 | 1.120 | 0.420 |
| Interview session, cached | 0.012 | 0.215 (0.200 on gpt-6.2-sol) | 0.430 | 0.165 |
| Match score | 0.001 | 0.019 | 0.038 | 0.014 |
| Cover letter draft | 0.001 | 0.024 | 0.048 | 0.018 |

### Cost per paying user per month (USD)

| Usage profile | Small tier | Mid tier | Top tier |
|---|---|---|---|
| Typical month: 12 tailoring runs, 2 target resumes, 6 reviews, 1 import, 1 interview, 20 match scores, 8 cover letters | 0.11 | 2.08 | 4.16 |
| Heavy month: 60 / 5 / 20 / 2 / 4 / 100 / 40 | 0.47 | 9.30 | 18.60 |
| Extreme month: 150 / 10 / 50 / 5 / 10 / 300 / 100 | 1.21 | 24.06 | 48.13 |

**Reading this:**

- The model tier decides everything. The small tier is about 20 times cheaper than the mid tier. Which tier
  gives good enough resumes is a quality question for the AI research, not a pricing question. The plans below
  are sized for the **mid tier**, so they stay safe if the small tier turns out not to be good enough. If simple
  steps (keyword extraction, match score, import) run on the small tier, the real cost falls by a third or more.
- Prompt caching matters only for the interview. It cuts that session by about 60 percent.
- An uncapped heavy user on the mid or top tier costs more than a 15 to 20 plan earns. A cap is required.
  "Unlimited AI" is not safe for this product.

### A credit scheme and what an allowance can hold

One credit is planned at **0.025 USD of cost on the mid tier**.

| Action | Credits | Mid-tier cost per credit (USD) |
|---|---|---|
| Small action: match score, cover letter draft, rewrite of one bullet or summary | 1 | 0.019 to 0.024 |
| Large action: tailor to a posting, resume for a target position, review of a whole resume, import | 3 | 0.014 to 0.024 |
| Interview session (up to 20 turns) | 8 | 0.027 |

The typical month above is about 100 credits. The heavy month is about 430.

Margin rule used: **AI cost at full use of the allowance stays under about 30 percent of net revenue**, where
net revenue is the price without VAT and after payment fees. Most users will not use the full allowance, so the
expected AI cost is nearer 10 to 20 percent.

| Price (tax-inclusive in the EU) | Net revenue, US sale | Net revenue, EU sale at 21% VAT | Allowance | AI cost at full use | Share of net (US / EU) |
|---|---|---|---|---|---|
| 15 a month | 13.75 | 11.15 | 120 credits | 3.00 | 22% / 27% |
| 19 for 30 days | 17.55 | 14.25 | 120 credits | 3.00 | 17% / 21% |
| 39 for 90 days | 36.55 | 29.78 | 360 credits | 9.00 | 25% / 30% |
| 29 a month | 27.05 | 22.02 | 250 credits | 6.25 | 23% / 28% |
| 9 top-up | 8.05 | 6.49 | 100 credits | 2.50 | 31% / 39% |

Net revenue assumes a merchant-of-record fee of 5 percent plus 0.50 per sale. EUR is treated as equal to USD
for simplicity; that understates EU revenue if the euro is worth more than the dollar.

**What 120 credits hold:** for example 1 import (3), 1 interview (8), 20 tailoring runs (60), 5 whole-resume
reviews (15), 20 match scores (20) and 14 cover letters (14).

**Free trial of AI:** 10 one-time credits cost at most 0.25 USD per signup on the mid tier. Give them only to
accounts with a verified e-mail, because free AI attracts abuse.

Also needed, whatever the plan: a per-day rate limit, a per-action size limit (a 40-page upload must not run),
and the operator view of AI cost per user that PROJECT.md already lists.

---

## Payment and tax notes

Kept short. The payment research covers the technical side. Where the owner's business is established changes
the tax duties; it is not known here.

**Price display**

| Market | Display | Note |
|---|---|---|
| EU | Tax-inclusive | Consumer prices must show the total price with VAT. VAT is that of the customer's country (17 to 27 percent). One shelf price in EUR means a different net per country. Not re-verified against the legal text today. |
| UK | Tax-inclusive | Total price with 20 percent VAT. Not re-verified against the legal text today. |
| US | Tax added at checkout | Sales tax on software services differs by state; some states do not tax it. Simplify states that sales tax may be added at checkout. |
| Canada | Tax added at checkout | GST/HST, and provincial tax in some provinces. |

**Currencies.** Show USD, EUR, GBP and CAD. Competitors use round local numbers, not live conversion:
Resume.io charges 2.95 for the trial in both EUR and GBP, then 24.95 EUR against 20.95 GBP. Set CAD prices from
the exchange rate at launch.

**Tax registration if the owner sells directly**

| Market | Rule | Source |
|---|---|---|
| EU | A seller outside the EU has no threshold: VAT is due from the first sale to a consumer. The non-Union One Stop Shop gives one registration and one return for all member states. An EU seller uses the Union scheme. | https://www.revenue.ie/en/vat/vat-ecommerce/non-union-scheme/index.aspx |
| UK | A business outside the UK that sells digital services to UK consumers must register for UK VAT. The page names no threshold. | https://www.gov.uk/guidance/the-vat-rules-if-you-supply-digital-services-to-private-consumers (last updated 2022-03-28) |
| Canada | A non-resident vendor registers under the simplified GST/HST regime when sales to Canadian consumers pass 30,000 CAD in 12 months. | https://www.canada.ca/en/revenue-agency/services/tax/businesses/topics/gst-hst-businesses/digital-economy-gsthst/find-out-need-register/cross-border-threshold-amounts.html |
| US | Each state has its own threshold and its own rule on software services. | Not researched today. |

**Fee levels**

| Route | Fee | Who handles tax | Source |
|---|---|---|---|
| Paddle (merchant of record) | 5% + 0.50 USD per sale. Products under 10 USD need a custom agreement. | Paddle registers, collects, files and pays. It also handles chargebacks and billing support. | https://www.paddle.com/pricing |
| Polar (merchant of record) | Starter: 5% + 0.50 USD, no monthly fee. +1.5% for non-US cards. 15 USD per dispute. Lower rates on paid monthly plans. | Polar | https://polar.sh/resources/pricing |
| Stripe Managed Payments (merchant of record) | 3.5% on top of standard processing. With US cards (2.9% + 0.30 USD) that is about 6.4% + 0.30. With EEA cards (1.5% + 0.25 EUR) about 5% + 0.25. Only through Stripe Checkout. Businesses in the US, Canada, the UK and most of Europe are eligible after a review. | Stripe | https://stripe.com/managed-payments/pricing ; https://docs.stripe.com/payments/managed-payments/eligibility |
| Stripe as processor, with Billing and Tax | US cards 2.9% + 0.30 USD, plus Billing 0.7%, plus Tax Basic 0.5%: about 4.1% + 0.30. EEA cards from 1.5% + 0.25 EUR, about 2.7% + 0.25. | The owner registers and files in every jurisdiction. Stripe Tax only calculates and collects. | https://stripe.com/us/pricing ; https://stripe.com/pricing |
| Lemon Squeezy | 5% + 0.50 USD | **Not an option:** closed to new sign-ups, shuts down on 2027-03-31. | https://www.lemonsqueezy.com/pricing |

On a 19 USD sale a merchant of record keeps about 1.45 (7.6 percent). Stripe as a plain processor keeps about
1.08 in the US (5.7 percent). The gap is one to two points of revenue. For a solo owner selling in four tax
regions from the first day, the merchant of record is worth that gap.

**What fees mean for price points.** The fixed 0.50 takes 10 percent of a 5 sale, on top of the 5 percent. Do
not sell anything under about 9. This is one more reason against small credit packs and weekly plans.

**What the pass model saves.** A pass that does not renew needs no renewal reminders, no failed-payment
recovery, no proration and no cancel flow. The 14-day withdrawal right in the EU and the UK still applies to
the purchase. A merchant of record applies those rules at checkout.

---

## Three pricing options

All prices are illustrative. USD and CAD are before tax. EUR and GBP include VAT. One credit is as defined in
"AI unit cost".

### The free tier shared by Options 1 and 2

| Area | Free |
|---|---|
| Library | Unlimited items; one content language; tags and alternative wordings included (they deepen the library and cost nothing) |
| Resumes | 3 active resumes, including derived resumes that follow their parent |
| Composer and preview | Full |
| Templates | 2 built-in templates; fonts, colours and spacing; section order |
| PDF | Unlimited, no watermark, A4 and US Letter |
| Releases | 3 frozen releases, always downloadable |
| History | Undo, and the last 7 days of history |
| Quality checks | Spelling, content lint, page limit |
| Match score | The score and the top 5 missing keywords |
| Application log | Unlimited |
| Cover letters | 1, written by hand |
| AI | 10 one-time credits after e-mail verification |

Paid in both options: unlimited resumes; all templates and all settings (two columns); ATS-first DOCX; the
anonymized variant; unlimited named releases; compare; full history; the ATS text-extraction check; the full
match report; unlimited cover letters; more content languages; the AI allowance.

### Option 1 — Freemium subscription with an AI allowance

| | Free | Plus | Pro |
|---|---|---|---|
| Price, monthly | 0 | 15 USD / 15 EUR / 13 GBP | 29 USD / 29 EUR / 25 GBP |
| Price, quarterly | — | 36 USD / 36 EUR / 30 GBP | 69 USD / 69 EUR / 59 GBP |
| Renewal | — | Automatic, with a reminder 7 days before | Same |
| Resumes | 3 | Unlimited | Unlimited |
| Outputs | PDF | PDF, DOCX, anonymized variant | Same |
| Versioning | 3 releases, 7 days of history | Unlimited releases, compare, full history | Same |
| AI allowance | 10 credits once | 120 credits a month | 250 credits a month, and selection by rules |
| Top-up | — | 100 credits for 9 | Same |

**Pros**

- The model every competitor uses. Buyers understand it at once.
- Recurring revenue, and extra income from customers who stay subscribed.
- Two paid levels let heavy AI users pay more.

**Cons**

- Customers need the product for two or three months, so the "recurring" part is short.
- Income from forgotten renewals is the income that brings refund requests, chargebacks and bad reviews.
- It carries the most rules: the EU withdrawal function, the UK subscription regime from 2027, US state
  auto-renewal laws.
- It is the most work to build and to emulate: renewals, failed payments, proration between Plus and Pro,
  cancel flows.
- Two paid levels are hard to explain before there is any usage data.

### Option 2 — Search Pass (time-limited, no automatic renewal)

| | Free | Search Pass 30 | Search Pass 90 |
|---|---|---|---|
| Price | 0 | 19 USD / 19 EUR / 16 GBP | 39 USD / 39 EUR / 33 GBP |
| Length | — | 30 days | 90 days |
| Renewal | — | None. An opt-in "renew automatically" switch can be added later. | Same |
| What it unlocks | — | Everything paid | Everything paid |
| AI allowance | 10 credits once | 120 credits for the pass | 360 credits for the pass |
| Top-up (pass holders only) | — | 100 credits for 9 USD / 9 EUR / 8 GBP | Same |
| When it ends | — | The account returns to Free. Nothing is deleted. Resumes above the free limit become read-only. Released files stay downloadable. | Same |

**Pros**

- It matches how job seekers buy: a search of about 12 weeks fits one 90-day pass.
- No renewal surprise. That is a selling point against Resume.io, Zety and the weekly plans.
- The fewest renewal rules to meet in the EU, the UK and the US.
- The simplest billing: one payment, one end date. It is also the easiest to emulate.
- The 90-day pass collects up front what a monthly plan would collect only if the customer stayed three months.
- One paid level. The only choice is the length.

**Cons**

- No income from customers who would have stayed subscribed without thinking about it.
- A long search needs a second purchase. Some customers will not come back.
- Revenue is uneven from month to month and harder to forecast than subscriptions.
- A user who is employed and edits a resume twice a year has no fitting plan.
- A fixed pool of credits for 90 days can run out early. Top-ups must be easy.

### Option 3 — Free product, AI paid per use with credits

| | Free | Credit packs |
|---|---|---|
| Price | 0 | 40 credits for 5; 100 credits for 12; 250 credits for 25 (USD or EUR; GBP 4 / 10 / 21) |
| Non-AI features | All of them, including DOCX, releases, compare and unlimited resumes | — |
| AI | 10 credits once | Paid by credits; credits last 12 months |
| Renewal | — | None |

**Pros**

- Cost and income move together. No user can cost more than they paid.
- The easiest offer to accept: no plan, no commitment.
- The fewest rules, and no cancel flow at all.
- The free product is strong, which helps word of mouth.

**Cons**

- Lowest income per customer. Many will buy the 5 pack once.
- Everything that is costly to build and unique here (versioning, DOCX, derived resumes) is given away. A user
  who does AI work in a free chat assistant never pays.
- The fixed payment fee takes about 15 percent of a 5 sale. Paddle asks for a custom agreement under 10 USD.
- People use less when every click has a price. That hurts the AI features the owner wants used.
- No competitor sells this way, so there is no proof that it works in this market.

### Side by side

| Criterion | Option 1: subscription | Option 2: Search Pass | Option 3: credits |
|---|---|---|---|
| Fits a need of weeks or months | Partly | Yes | Yes |
| Expected income per paying customer (estimate) | 25 to 45 | 30 to 45 | 5 to 15 |
| Complaint and refund risk | Highest | Low | Lowest |
| Rules to meet | Most | Few | Fewest |
| Work to build and emulate | Most | Little | Little |
| AI cost risk | Capped by the allowance | Capped by the allowance | None |
| Pays for the non-AI value | Yes | Yes | No |
| Proof in the market | 14 of 14 | 1 of 14 (Novoresume) | 0 of 14 |

The income estimates assume 1.5 to 3 paid months and are not measured.

---

## Recommended option and free tier

### Recommendation: Option 2, the Search Pass

Sell one paid level as a 30-day pass (19) and a 90-day pass (39), with no automatic renewal, 120 AI credits per
30 days, and top-ups for pass holders.

**Why this one**

1. **It matches the buying pattern.** The median duration of unemployment in the US is about 12 weeks, and
   Huntr's median time to a first offer is 102 days. A 90-day pass is that length.
2. **It turns the category's weakness into a selling point.** "You pay once. It never renews by itself." is a
   claim that Resume.io, Zety, Teal's weekly plan and Simplify cannot make.
3. **It needs the least compliance work,** at a time when the EU has just added the withdrawal function and
   the UK regime starts in 2027.
4. **It is the least work in the last phases.** One payment and one end date. The payment emulation is then
   just: click pay, redirect, set the pass end date.
5. **It gives up little.** A subscription earns more only from customers who stay past month three, and most of
   that income here would come from people who forgot to cancel.
6. **It is reversible.** Adding an opt-in "renew automatically" switch later makes it Option 1 for those who
   want it. Going from subscriptions to passes later is much harder.

**What to keep free, so the core value is felt before any payment**

The user must be able to do this without paying: fill a library (with one AI import), build a resume for a
position, derive two job resumes from it, change the parent and see the children follow, export a clean PDF,
and freeze a release. That is the whole "one library, many resumes" story. The paywall then sits at **scale and
polish**: the fourth resume, DOCX, the anonymized variant, compare, more templates, and AI beyond the trial.

Three things to hold firm on:

- **PDF stays free and clean.** No watermark and no download paywall. This is where competitors lose trust.
- **The library is never limited.** It is the asset that brings the customer back for the next search.
- **AI import is in the free trial.** Typing a whole career by hand is the biggest barrier to a first resume.
  One import costs about 0.07 USD on the mid tier.

**Open choices for the owner** (the emulation can test each one)

| Choice | Default proposed | Alternative |
|---|---|---|
| DOCX | Paid, and labelled as paid from the first screen | Free, with the resume count as the main paywall |
| Free resume count | 3 | 2 (earlier paywall) or 5 (stronger free tier) |
| Free AI trial | 10 credits once | 5 credits a month, as Novoresume does with 2 |
| Prices | 19 and 39 | 15 and 35, or 24 and 49 (closer to Kickresume and Rezi) |
| Top-ups | Pass holders only | Also for free users (this adds Option 3 as a side door) |

**Confidence**

| Part of the recommendation | Confidence | Reason |
|---|---|---|
| Price range of 15 to 29 a month | MEDIUM | Eight vendor pages read directly; five more cross-checked |
| AI must be capped, and an allowance of about 120 credits is affordable | MEDIUM | Official model prices read today; token counts are estimates |
| Free tier content | MEDIUM | Derived from the core value and from competitor limits; not tested with users |
| Pass over subscription | LOW to MEDIUM | Reasoned from search-duration data and complaint patterns; only one competitor sells a pass, and no public data compares the two models |

**What real data would change the recommendation**

- **To Option 1 (subscription):** in the emulated checkout most buyers pick 30 days and buy again two or more
  times; or more than about 30 percent of pass holders are still active after day 90; or many users are
  employed and edit a little every month.
- **To Option 3 (credits), or to top-ups for everyone:** users hit the AI paywall first by a wide margin and
  seldom hit the resume, DOCX or release limits; or pass conversion is under 1 percent while the AI trial is
  used up by most users.
- **To a lower price:** more than half of checkout starts are abandoned at the price step at 19 and 39, and a
  cohort shown 15 and 35 does clearly better.
- **To a smaller allowance or a cheaper model:** measured cost per credit is above 0.035 USD, or the median
  pass holder uses more than 80 percent of the credits.
- **To a larger allowance:** the median pass holder uses under 30 percent. Then the allowance can become a
  selling point at no real cost.

---

## What to measure with the payment emulation

The emulation shows what users **choose** and where they **stop**. It does not show what they will **pay**: a
click that costs nothing overstates conversion. Read every number as a comparison between variants, not as a
forecast. Tell testers that no money is taken.

**Events to record** (each with the user, the time and the plan state)

| Group | Event | Why |
|---|---|---|
| Limits | Each limit hit, by type: 4th resume, DOCX, anonymized variant, 4th release, compare, history older than 7 days, 3rd template, ATS check, 2nd cover letter, AI trial used up, AI allowance used up | Shows which limit carries the paywall |
| Limits | The first limit a user ever hits, and the days since sign-up | Shows where the paywall really is, and how early |
| Limits | What the user does next: leaves, works around it (deletes a resume to make room), or opens the pricing page | Shows whether a limit sells or only annoys |
| Checkout | Pricing page viewed; plan selected (30 or 90 days); emulated pay clicked; emulated payment completed | The funnel, step by step |
| Checkout | Which paywall the user came from | Links income to a feature |
| Checkout | Price variant shown (if price points are tested by cohort) | Price sensitivity, as a comparison |
| AI | Credits used per user per day, by action type | Sizes the allowance and the weights |
| AI | Real tokens and real cost per action and per user | Replaces the estimates in this file |
| AI | Share of free users who use all 10 trial credits; what they spent them on | Shows whether the trial sells the pass |
| AI | Share of pass holders at 50, 80 and 100 percent of the allowance; top-up clicks | Shows whether the cap is right |
| AI | Proposals accepted against rejected, by action type | Paying for AI only makes sense if the output is kept |
| Pass life | Active days per pass; last active day; resumes and releases made during the pass | Shows whether 30 or 90 days is the right length |
| Pass life | What happens at expiry: buys again, stays on Free, or goes quiet | The re-purchase rate decides pass against subscription |
| Core value | Resumes per user; derived resumes per user; releases per user; time from sign-up to first export | Shows whether "one library, many resumes" is felt on the free tier |

**Questions the data should answer before real payments are connected**

1. Which limit do users hit first, and which limit most often comes before a purchase?
2. Is the free tier too generous (few users hit any limit) or too tight (users leave before a second resume)?
3. Do buyers pick 30 or 90 days? If almost all pick one, drop or re-price the other.
4. What does one credit really cost, and how much of the allowance does the median pass holder use?
5. Does the 10-credit trial lead to a purchase, or do users stop when it ends?
6. How many pass holders are still active on day 31 and on day 91?

**Settings the emulation should make changeable without a code change:** the free limits, the credit weights,
the allowance per plan, the prices shown, and the pass lengths.

---

## Success metrics

No benchmark for resume builders was found. The ranges below come from general software and subscription
sources.

| Metric | Proposed definition for this product | Typical range | Source |
|---|---|---|---|
| Activation | A new user has a library with at least one job and five bullets, has two resumes built from it, and has exported once, within 7 days | Average 34%, median 25% across 500+ products; software only: average 36%, median 30% | https://www.lennysnewsletter.com/p/what-is-a-good-activation-rate |
| Free to paid | Share of sign-ups that buy a pass within 30 days | 3 to 5% is good and 8 to 12% is great for self-serve freemium (ChartMogul); 3.7% average (First Page Sage) | https://chartmogul.com/reports/saas-conversion-report/ ; https://www.crazyegg.com/blog/free-to-paid-conversion-rate/ |
| Mobile-app reference | Trial to paid by day 35 | 10.7% median with a hard paywall, 2.1% with freemium. Mobile apps, so only a rough guide. | https://www.revenuecat.com/blog/growth/subscription-app-trends-benchmarks-2026 |
| Churn (if subscriptions are added) | Monthly share of subscribers who cancel | 3 to 5% a month is good for consumer software (Lenny Rachitsky with ProfitWell data); about 6.5% consumer average (Recurly, 2021). Expect far higher here, because finding a job ends the need. | https://www.lennysnewsletter.com/p/monthly-churn-benchmarks ; https://recurly.com/research/churn-rate-benchmarks/ |
| AI apps | 12-month retention on monthly plans | 36% worse than non-AI apps, with higher income per user in year one | https://www.revenuecat.com/blog/growth/subscription-app-trends-benchmarks-2026 |

**Metrics that fit this product better than churn**

| Metric | First target to test (assumption, not a benchmark) |
|---|---|
| Activation, as defined above | 30% |
| Free to paid within 30 days | 3% |
| Income per paying customer over 12 months | 35 USD or more |
| Re-purchase rate at pass expiry | 20% or more of 30-day passes |
| Gross margin after AI cost and payment fees | 70% or more |
| AI cost per paying customer per 30 days | Under 3 USD |
| Refund and chargeback rate | Under 2% of payments |
| Reactivation: former payers who buy again within 24 months | Measure; no target yet |

The success metric in PROJECT.md is still open. A fitting first choice is: **paying customers per month, with
gross margin at 70 percent or more**.

---

## Sources

All read on 2026-12-25.

**Competitor pricing — vendor pages**

- https://www.rezi.ai/pricing
- https://resume.io/pricing and https://resume.io/uk/pricing.html
- https://www.kickresume.com/en/pricing/
- https://enhancv.com/pricing/ and http://help.enhancv.com/en/articles/1245494-do-i-save-with-a-quarterly-or-semiannual-plan
- https://novoresume.com/pricing and https://novoresume.com/page/pricing
- https://flowcv.com/pricing
- https://huntr.co/pricing
- https://resumeworded.com/get-pro?currency=USD
- https://www.careerflow.ai/pricing-page
- https://help.simplify.jobs/articles/5623502-whats-included-in-simplify-features-and-pricing
- https://www.jobscan.co/blog/jobscan-vs-teal/ and https://www.jobscan.co/blog/jobscan-vs-rezi/
- Not readable: https://www.tealhq.com/pricing (403), https://help.tealhq.com/en/articles/9530153-teal-vs-teal (403),
  https://zety.com/pricing (timeout), https://zety.com/help-center/billing (timeout), https://app.jobscan.co/plan
  (empty), https://www.myperfectresume.com/pricing (timeout)

**Competitor pricing — third parties (lower trust)**

- https://frontdeskreview.com/software/resume-builders/teal/
- https://frontdeskreview.com/software/resume-builders/zety/
- https://frontdeskreview.com/software/resume-builders/enhancv
- https://academy.techpresso.co/reviews/is-simplify-plus-worth-it
- https://www.trustpilot.com/review/resume.io ; https://www.sikayetvar.com/en/zety-us ;
  https://www.complaintsboard.com/my-perfect-resume-b101103

**Rules and enforcement**

- https://www.dlapiper.com/en/insights/publications/2025/07/ftcs-click-to-cancel-rule-voided
- https://www.ftc.gov/news-events/news/press-releases/2024/08/ftc-takes-action-against-carecom-deceiving-caregivers-about-wages-availability-jobs-its-site
- https://www.hklaw.com/en/insights/publications/2025/09/ftc-steps-up-subscription-enforcement-after-click-to-cancel-rule-struck-down
- https://www.hoganlovells.com/en/publications/eu-consumer-protection-law-update-new-mandatory-withdrawal-button-what-online-traders-need-to-know
- https://www.reedsmith.com/articles/dmcc-subscription-rules-delayed-to-spring-2027-key-takeaways-from-the-consultation-response/
- https://dwfgroup.com/en-au/news-and-insights/insights/2026/10/dmcca-subscription-contracts-regime-preparing-for-the-new-restrictions

**Job search length**

- https://www.bls.gov/news.release/empsit.t12.htm
- https://huntr.co/research/job-search-trends-q3-2026

**AI prices**

- https://platform.claude.com/docs/en/about-claude/pricing
- https://developers.openai.com/api/docs/pricing
- https://aistudio.google.com/docs/pricing

**Payments and tax**

- https://www.paddle.com/pricing
- https://polar.sh/resources/pricing
- https://www.lemonsqueezy.com/pricing
- https://stripe.com/us/pricing ; https://stripe.com/pricing ; https://stripe.com/managed-payments/pricing ;
  https://docs.stripe.com/payments/managed-payments/eligibility
- https://www.revenue.ie/en/vat/vat-ecommerce/non-union-scheme/index.aspx
- https://www.gov.uk/guidance/the-vat-rules-if-you-supply-digital-services-to-private-consumers
- https://www.canada.ca/en/revenue-agency/services/tax/businesses/topics/gst-hst-businesses/digital-economy-gsthst/find-out-need-register/cross-border-threshold-amounts.html

**Benchmarks**

- https://www.lennysnewsletter.com/p/what-is-a-good-activation-rate
- https://www.lennysnewsletter.com/p/monthly-churn-benchmarks
- https://chartmogul.com/reports/saas-conversion-report/
- https://www.crazyegg.com/blog/free-to-paid-conversion-rate/
- https://recurly.com/research/churn-rate-benchmarks/
- https://www.revenuecat.com/blog/growth/subscription-app-trends-benchmarks-2026

---

## Confidence and gaps

### Confidence by area

| Area | Confidence | Notes |
|---|---|---|
| Competitor prices: Rezi, Resume.io, Kickresume, Huntr, Resume Worded, Careerflow, Simplify, FlowCV (yearly) | MEDIUM | Read on the vendor's page today. One reading each. |
| Competitor prices: Teal, Jobscan | MEDIUM to LOW | Vendor pricing pages not readable. Figures agree across the vendor's other pages and several third parties. |
| Competitor prices: Zety, Enhancv, Novoresume | LOW | Third-party or snippet only, and conflicting for Enhancv. Unverified. |
| Free-tier and paywall contents | MEDIUM | Read on vendor pages. Rezi's page contradicts itself on the Lifetime plan. |
| Pricing patterns | MEDIUM | Follows from the table. The sample is 14 products. |
| Complaints | LOW | Self-selected reviews. No measure of how common they are. |
| Regulation | MEDIUM | Law-firm summaries, cross-checked. The UK start date differs between sources. Not legal advice. |
| How job seekers buy | MEDIUM | BLS is solid but US only and unemployed only. Huntr describes its own users. |
| AI prices | MEDIUM | Official pages read today. |
| AI token counts and cost per action | LOW to MEDIUM | Estimates. They must be replaced by measured usage. |
| Payment fees | MEDIUM | Vendor pages read today. Stripe's own pages are not fully consistent on how the 3.5% stacks. |
| Tax rules | LOW to MEDIUM | Short official summaries only. US state rules and the EU and UK price-display texts were not researched today. |
| Success benchmarks | LOW to MEDIUM | General software and mobile-app data. Nothing specific to resume builders. |
| The three options and the recommendation | MEDIUM for prices and the free tier; LOW to MEDIUM for pass over subscription | See "Recommended option and free tier". |

The confidence labels follow the project's research rule: a web finding that was cross-checked is MEDIUM at
most, and a single web source is LOW.

### Gaps

- **Prices in USD and GBP** for Resume.io (USD), Kickresume and FlowCV were not shown from the EU location.
- **Teal, Jobscan, Zety, Enhancv and Novoresume prices** need one manual look in a browser before they are
  quoted anywhere.
- **FlowCV's monthly and quarterly prices** were not rendered.
- **No data on conversion or churn for resume builders** was found. Vendors do not publish it.
- **No data on job seekers who are employed.** They may buy differently from the unemployed.
- **No data from the EU, the UK or Canada on search length.** The figures are from the US.
- **Token counts are estimates.** Measure them in the first AI phase and update the credit weights.
- **Willingness to pay is unknown.** The emulation shows choices, not payments. The first weeks of real payments
  are the real test.
- **Tax and consumer law need a professional check** before launch: the withdrawal right for a pass used at
  once, the wording of the pre-purchase information, and US state rules.
- **Exchange rates were not checked.** EUR is treated as equal to USD in the margin table.
- **Spanish-speaking markets outside Spain** may need lower prices. This was not researched.

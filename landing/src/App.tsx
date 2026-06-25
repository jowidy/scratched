import { useEffect, useRef, useState, type CSSProperties } from "react";

type CSSVars = CSSProperties & Record<`--${string}`, string | number>;

const policyTerms = [
  "Keep",
  "direct",
  "questions",
  "and",
  "real",
  "deadlines;",
  "archive",
  "newsletters",
  "and",
  "noise",
  "reversibly.",
];

const categorySwatches = [
  { name: "Clients", color: "#78b7ff", detail: "People waiting on a reply stay visible until you answer." },
  { name: "Finance", color: "#ffd36b", detail: "Failed payments and live account issues stay in front of you." },
  { name: "Legal", color: "#ff7d9d", detail: "Contracts, disputes, and formal notices are kept for review." },
  { name: "FYI", color: "#7cf5c7", detail: "Updates with no action move out of the inbox with an undo label." },
];

const providers = ["OpenAI", "Anthropic", "Codex-ready"];

const accounts = [
  { name: "Work", count: 428 },
  { name: "Studio", count: 186 },
  { name: "Personal", count: 312 },
  { name: "Side project", count: 91 },
];

const repoUrl = "https://github.com/jowidy/scratched";
const downloadUrl = "https://github.com/jowidy/scratched/releases/latest/download/Scratched-win-x64.zip";
const checksumUrl = "https://github.com/jowidy/scratched/releases/latest/download/Scratched-win-x64.zip.sha256.txt";

const clamp = (value: number, min = 0, max = 1) => Math.min(Math.max(value, min), max);

function App() {
  const heroRef = useRef<HTMLElement | null>(null);
  const reductionRef = useRef<HTMLElement | null>(null);
  const ctaRef = useRef<HTMLElement | null>(null);
  const [scrub, setScrub] = useState(54);
  const [locked, setLocked] = useState(true);
  const [policyIndex, setPolicyIndex] = useState(0);
  const [activeCategory, setActiveCategory] = useState(categorySwatches[0]);
  const [undoValue, setUndoValue] = useState(58);
  const [magnetized, setMagnetized] = useState(false);
  const [provider, setProvider] = useState(providers[0]);
  const [threadCount, setThreadCount] = useState(248);
  const [recoveryQuery, setRecoveryQuery] = useState('label:"Scratched/Undo/2026-06-25"');
  const [recoveryStatus, setRecoveryStatus] = useState("Ready to search");
  const [ctaVisible, setCtaVisible] = useState(false);

  useEffect(() => {
    const interval = window.setInterval(() => {
      setPolicyIndex((current) => (current + 1) % policyTerms.length);
    }, 1800);

    return () => window.clearInterval(interval);
  }, []);

  useEffect(() => {
    const section = reductionRef.current;
    if (!section) {
      return;
    }

    let frame = 0;
    const updateCount = () => {
      frame = 0;
      const rect = section.getBoundingClientRect();
      const travel = window.innerHeight + rect.height;
      const progress = clamp((window.innerHeight - rect.top) / travel);
      const nextCount = Math.round(248 - progress * 231);
      setThreadCount(Math.max(17, nextCount));
    };

    const onScroll = () => {
      if (frame === 0) {
        frame = window.requestAnimationFrame(updateCount);
      }
    };

    updateCount();
    window.addEventListener("scroll", onScroll, { passive: true });
    window.addEventListener("resize", onScroll);

    return () => {
      if (frame !== 0) {
        window.cancelAnimationFrame(frame);
      }
      window.removeEventListener("scroll", onScroll);
      window.removeEventListener("resize", onScroll);
    };
  }, []);

  useEffect(() => {
    const cta = ctaRef.current;
    if (!cta) {
      return;
    }

    const observer = new IntersectionObserver(
      ([entry]) => {
        if (entry.isIntersecting) {
          setCtaVisible(true);
          observer.disconnect();
        }
      },
      { threshold: 0.35 },
    );

    observer.observe(cta);
    return () => observer.disconnect();
  }, []);

  const handleHeroPointer = (event: React.PointerEvent<HTMLElement>) => {
    const target = heroRef.current;
    if (!target) {
      return;
    }

    const bounds = target.getBoundingClientRect();
    const x = clamp((event.clientX - bounds.left) / bounds.width);
    const y = clamp((event.clientY - bounds.top) / bounds.height);

    target.style.setProperty("--mx", `${x * 100}%`);
    target.style.setProperty("--my", `${y * 100}%`);
    target.style.setProperty("--tilt-x", `${(0.5 - y) * 7}deg`);
    target.style.setProperty("--tilt-y", `${(x - 0.5) * 9}deg`);
    target.style.setProperty("--scratch-shift", `${(x - 0.5) * 22}px`);
  };

  const searchRecovery = async () => {
    setRecoveryStatus(`Found "${recoveryQuery}" in 0.18s`);
    try {
      await navigator.clipboard?.writeText(recoveryQuery);
      setRecoveryStatus(`Copied recovery search: ${recoveryQuery}`);
    } catch {
      setRecoveryStatus(`Recovery search ready: ${recoveryQuery}`);
    }
  };

  const totalAccounts = accounts.reduce((sum, account) => sum + account.count, 0);
  const undoLabel = undoValue < 35 ? "Before the sweep" : undoValue < 70 ? "After label edits" : "Ready to restore";

  return (
    <main>
      <a className="skip-link" href="#product-lab">
        Skip to product details
      </a>

      <section
        id="top"
        ref={heroRef}
        className="hero scratch-metal"
        onPointerMove={handleHeroPointer}
        aria-labelledby="hero-title"
      >
        <nav className="nav" aria-label="Primary navigation">
          <a className="brand" href="#top" aria-label="Scratched home">
            <span className="brand-mark" aria-hidden="true">
              S
            </span>
            <span>Scratched</span>
          </a>
          <div className="nav-links">
            <a href="#motion">Motion</a>
            <a href="#safety">Safety</a>
            <a href="#recover">Recover</a>
            <a href={repoUrl} target="_blank" rel="noreferrer">
              GitHub
            </a>
            <a className="nav-download" href={downloadUrl}>
              Download
            </a>
          </div>
        </nav>

        <div className="hero-grid">
          <div className="hero-copy">
            <p className="eyebrow">A Windows inbox agent for Gmail</p>
            <h1 id="hero-title">Scratched</h1>
            <p className="hero-lede">
              Scratched reads your Gmail inbox, keeps the threads that still need you, and sets the rest
              aside with a dated undo label. Nothing is deleted. Drafts are written only when you ask.
            </p>
            <div className="hero-actions" aria-label="Landing page actions">
              <a className="primary-action" href={downloadUrl}>
                Download for Windows
              </a>
              <a className="secondary-action" href={repoUrl} target="_blank" rel="noreferrer">
                View source
              </a>
              <a className="secondary-action" href="#product-lab">
                See how it works
              </a>
            </div>
            <p className="release-note">
              Self-contained Windows x64 zip. <a href={checksumUrl}>Verify SHA-256</a>.
            </p>
          </div>

          <div className="hero-stage" aria-label="Animated Scratched inbox cleanup preview">
            <div className="desktop-shell">
              <div className="window-bar">
                <span></span>
                <span></span>
                <span></span>
              </div>
              <div className="inbox-scrape">
                <div className="thread-stream" aria-hidden="true">
                  {["Client awaiting reply", "Newsletter", "Payment failed", "Cold outreach", "Deadline Friday"].map(
                    (item, index) => (
                      <span className="scrape-thread" style={{ "--i": index } as CSSVars} key={item}>
                        <small>{item}</small>
                        <b></b>
                      </span>
                    ),
                  )}
                </div>
                <div className="kept-stack">
                  <p>Still needs you</p>
                  <span></span>
                  <span></span>
                  <span></span>
                </div>
              </div>
            </div>
            <div className="tray-pulse" aria-label="Tray icon actively watching for cleanup runs">
              <div className="tray-icon" aria-hidden="true">
                <span></span>
              </div>
              <p>Morning sweep ready</p>
            </div>
          </div>
        </div>
      </section>

      <section id="product-lab" className="section intro-band" aria-labelledby="lab-title">
        <div className="section-heading">
          <p className="eyebrow">The one job</p>
          <h2 id="lab-title">Keep open loops. Set aside the rest. Make every move reversible.</h2>
        </div>
        <div className="delight-grid">
          <article className="glass-panel glint-panel paper-trail" aria-labelledby="trail-title">
            <div className="panel-header">
              <h3 id="trail-title">Reversible paper trail</h3>
              <span>Reveal</span>
            </div>
            <div className="trail-row" aria-label="Hover or focus a label to reveal its reverse state">
              {["Clients", "Finance", "Legal", "FYI"].map((label) => (
                <button className="trail-slip" type="button" key={label}>
                  <span className="slip-front">{label}</span>
                  <span className="slip-back">Undo {label}</span>
                </button>
              ))}
            </div>
          </article>

          <article className="glass-panel glint-panel progress-panel" aria-labelledby="rail-title">
            <div className="panel-header">
              <h3 id="rail-title">Run progress rail</h3>
              <span>Live</span>
            </div>
            <div className="run-rail" aria-label="Animated run progress">
              {["Read", "Judge", "Preview", "Label"].map((step) => (
                <div className="rail-step" key={step}>
                  <i aria-hidden="true"></i>
                  <span>{step}</span>
                </div>
              ))}
            </div>
          </article>
        </div>
      </section>

      <section id="motion" className="section scrubber-section" aria-labelledby="scrubber-title">
        <div className="section-heading">
          <p className="eyebrow">Before and after</p>
          <h2 id="scrubber-title">Preview the sweep before anything moves.</h2>
        </div>

        <div className="scrubber-shell glint-panel" style={{ "--scrub": `${scrub}%` } as CSSVars}>
          <div className="scrubber-viewport" aria-label="Before and after inbox scrubber preview">
            <div className="scrub-before">
              <p>Before</p>
              {["Newsletter stack", "Reply-all drift", "Cold pitch", "Payment alert"].map((item) => (
                <span key={item}>{item}</span>
              ))}
            </div>
            <div className="scrub-after">
              <p>After</p>
              {["Needs reply", "Payment issue", "Deadline kept", "FYI archived"].map((item) => (
                <span key={item}>{item}</span>
              ))}
            </div>
            <div className="scrub-handle" aria-hidden="true"></div>
          </div>
          <label className="range-label" htmlFor="scrub-range">
            Cleanup view
          </label>
          <input
            id="scrub-range"
            type="range"
            min="8"
            max="92"
            value={scrub}
            onChange={(event) => setScrub(Number(event.target.value))}
            aria-valuetext={`${scrub}% after view`}
          />
        </div>
      </section>

      <section id="safety" className="section safety-grid" aria-labelledby="safety-title">
        <div className="section-heading">
          <p className="eyebrow">Guardrails</p>
          <h2 id="safety-title">The system shows its work before it touches your mail.</h2>
        </div>

        <article className="glass-panel glint-panel lock-panel" aria-labelledby="lock-title">
          <div className="panel-header">
            <h3 id="lock-title">Safety lock</h3>
            <span>{locked ? "Locked" : "Preview"}</span>
          </div>
          <button
            className={`lock-control ${locked ? "is-locked" : "is-open"}`}
            type="button"
            aria-pressed={locked}
            onClick={() => setLocked((current) => !current)}
          >
            <span className="lock-body" aria-hidden="true">
              <i></i>
            </span>
            <span>{locked ? "Commit locked" : "Preview unlocked"}</span>
          </button>
          <p className="small-copy">Mailbox changes stay behind a visible latch until the preview is reviewed.</p>
        </article>

        <article className="glass-panel glint-panel policy-panel" aria-labelledby="policy-title">
          <div className="panel-header">
            <h3 id="policy-title">Live policy highlighter</h3>
            <span>Sentence</span>
          </div>
          <p className="policy-sentence" aria-live="polite">
            {policyTerms.map((term, index) => (
              <span className={index === policyIndex ? "is-hot" : ""} key={`${term}-${index}`}>
                {term}
              </span>
            ))}
          </p>
        </article>

        <article className="glass-panel glint-panel swatch-panel" aria-labelledby="swatch-title">
          <div className="panel-header">
            <h3 id="swatch-title">Category swatches</h3>
            <span>{activeCategory.name}</span>
          </div>
          <div className="swatches" role="list" aria-label="Cleanup category colors">
            {categorySwatches.map((swatch) => (
              <button
                className={activeCategory.name === swatch.name ? "is-active" : ""}
                type="button"
                key={swatch.name}
                onClick={() => setActiveCategory(swatch)}
                style={{ "--swatch": swatch.color } as CSSVars}
              >
                <span aria-hidden="true"></span>
                {swatch.name}
              </button>
            ))}
          </div>
          <p className="small-copy">{activeCategory.detail}</p>
        </article>
      </section>

      <section className="section learning-band" aria-labelledby="learning-title">
        <div className="section-heading">
          <p className="eyebrow">Draft and learn</p>
          <h2 id="learning-title">Replies are drafted on demand and sent only by you.</h2>
        </div>
        <div className="learning-grid">
          <article className="glass-panel glint-panel draft-panel" aria-labelledby="draft-title">
            <div className="panel-header">
              <h3 id="draft-title">Draft typing shimmer</h3>
              <span>Typing</span>
            </div>
            <div className="draft-lines" aria-label="Animated cleanup draft preview">
              <span style={{ "--w": "92%" } as CSSVars}></span>
              <span style={{ "--w": "77%" } as CSSVars}></span>
              <span style={{ "--w": "64%" } as CSSVars}></span>
            </div>
            <p className="draft-copy">
              Thanks for sending this over. I can review today and send notes by 3.
            </p>
          </article>

          <article className="glass-panel glint-panel edit-panel" aria-labelledby="edit-title">
            <div className="panel-header">
              <h3 id="edit-title">Edit-learning tick</h3>
              <span>Learned</span>
            </div>
            <div className="rule-row">
              <span>Learned: shorter replies, concrete next step, no filler.</span>
              <svg viewBox="0 0 44 44" aria-label="Rule learned">
                <path d="M12 23.5 19 30 33 14" />
              </svg>
            </div>
          </article>

          <article className="glass-panel glint-panel undo-panel" aria-labelledby="undo-title">
            <div className="panel-header">
              <h3 id="undo-title">Undo timeline</h3>
              <span>{undoLabel}</span>
            </div>
            <input
              type="range"
              min="0"
              max="100"
              value={undoValue}
              onChange={(event) => setUndoValue(Number(event.target.value))}
              aria-label="Undo timeline"
              aria-valuetext={undoLabel}
            />
            <div className="timeline-marks" aria-hidden="true">
              <span>Scan</span>
              <span>Labels</span>
              <span>Restore</span>
            </div>
          </article>
        </div>
      </section>

      <section ref={reductionRef} className="section accounts-section" aria-labelledby="accounts-title">
        <div className="section-heading">
          <p className="eyebrow">Across accounts</p>
          <h2 id="accounts-title">Separate Gmail accounts, one calm count.</h2>
        </div>
        <div className="accounts-grid">
          <article className="glass-panel glint-panel magnet-panel" aria-labelledby="magnet-title">
            <div className="panel-header">
              <h3 id="magnet-title">Account magnet</h3>
              <span>{magnetized ? "Combined" : "Separate"}</span>
            </div>
            <div className={`account-orbit ${magnetized ? "is-magnetized" : ""}`}>
              {accounts.map((account, index) => (
                <span className="account-chip" style={{ "--i": index } as CSSVars} key={account.name}>
                  {account.name}
                  <b>{account.count}</b>
                </span>
              ))}
              <strong>{totalAccounts}</strong>
            </div>
            <button className="ghost-button" type="button" onClick={() => setMagnetized((current) => !current)}>
              {magnetized ? "Split accounts" : "Magnetize total"}
            </button>
          </article>

          <article className="glass-panel glint-panel provider-panel" aria-labelledby="provider-title">
            <div className="panel-header">
              <h3 id="provider-title">Provider toggle</h3>
              <span>{provider}</span>
            </div>
            <div className="provider-toggle" role="group" aria-label="AI provider">
              {providers.map((item) => (
                <button
                  className={provider === item ? "is-active" : ""}
                  type="button"
                  onClick={() => setProvider(item)}
                  key={item}
                >
                  {item}
                </button>
              ))}
            </div>
            <div className="provider-light" aria-hidden="true">
              <span></span>
            </div>
          </article>

          <article className="glass-panel glint-panel toast-panel" aria-labelledby="toast-title">
            <div className="panel-header">
              <h3 id="toast-title">Windows toast</h3>
              <span>Preview</span>
            </div>
            <div className="toast-preview" role="status" aria-live="polite">
              <span className="toast-mark">S</span>
              <div>
                <strong>Scratched finished a dry run</strong>
                <p>17 threads still need you. Nothing moved yet.</p>
              </div>
            </div>
          </article>
        </div>

        <div className="thread-counter" aria-live="polite">
          <span>{threadCount.toLocaleString()}</span>
          <p>inbox threads before the next morning sweep</p>
        </div>
      </section>

      <section id="recover" className="section recover-section" aria-labelledby="recover-title">
        <div className="section-heading">
          <p className="eyebrow">Recovery</p>
          <h2 id="recover-title">Undo a sweep with one recovery label.</h2>
        </div>
        <div className="recover-console glint-panel">
          <label htmlFor="recovery-search">Recovery search</label>
          <div className="recover-controls">
            <input
              id="recovery-search"
              value={recoveryQuery}
              onChange={(event) => {
                setRecoveryQuery(event.target.value);
                setRecoveryStatus("Ready to search");
              }}
            />
            <button type="button" onClick={searchRecovery}>
              Copy search
            </button>
          </div>
          <p aria-live="polite">{recoveryStatus}</p>
        </div>
      </section>

      <section ref={ctaRef} className={`section cta-section ${ctaVisible ? "is-visible" : ""}`} aria-labelledby="cta-title">
        <div className="etched-fragments" aria-hidden="true">
          <span></span>
          <span></span>
          <span></span>
          <span></span>
          <span></span>
        </div>
        <div className="cta-panel glint-panel">
          <p className="eyebrow">Ready for Windows</p>
          <h2 id="cta-title">Let your Gmail inbox keep only what still needs you.</h2>
          <p>
            Scratched is a local Windows app for people who want less inbox without losing the trail:
            every run can preview first, every archive is label-based, and every reply stays yours to send.
          </p>
          <div className="hero-actions">
            <a className="primary-action" href={downloadUrl}>
              Download for Windows
            </a>
            <a className="secondary-action" href={repoUrl} target="_blank" rel="noreferrer">
              View GitHub
            </a>
            <a className="secondary-action" href={checksumUrl}>
              Checksum
            </a>
          </div>
        </div>
      </section>
    </main>
  );
}

export default App;

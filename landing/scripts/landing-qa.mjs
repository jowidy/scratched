import { mkdir } from "node:fs/promises";
import { dirname, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import { chromium } from "playwright";
import { preview as vitePreview } from "vite";

const root = resolve(dirname(fileURLToPath(import.meta.url)), "..");
const artifacts = resolve(root, "qa-artifacts");
const requestedPort = Number(process.env.SCRATCHED_LANDING_QA_PORT ?? "0");
let baseUrl = "";

const moments = [
  ["cursor-reactive scratched-metal hero", ".scratch-metal"],
  ["inbox threads scraping into kept stack", ".inbox-scrape .scrape-thread"],
  ["animated tray icon pulse", ".tray-pulse"],
  ["reversible-label paper trail", ".paper-trail .trail-slip"],
  ["run-progress rail", ".run-rail"],
  ["hover glints on glass panels", ".glint-panel"],
  ["before/after inbox scrubber", ".scrubber-shell #scrub-range"],
  ["safety lock micro-animation", ".lock-control"],
  ["live policy sentence highlighter", ".policy-sentence .is-hot"],
  ["category color swatches", ".swatches button"],
  ["draft typing shimmer", ".draft-lines span"],
  ["edit-learning tick mark", ".rule-row svg"],
  ["undo timeline slider", ".undo-panel input"],
  ["account chips magnetize", ".account-chip"],
  ["provider toggle light-up", ".provider-toggle button"],
  ["Windows toast preview", ".toast-preview"],
  ["scroll-linked thread reduction counter", ".thread-counter span"],
  ["recovery-search copy interaction", "#recovery-search"],
  ["keyboard-focus polish", ".skip-link"],
  ["CTA etched fragment assembly", ".etched-fragments span"],
];

const repoUrl = "https://github.com/jowidy/scratched";
const downloadUrl = "https://github.com/jowidy/scratched/releases/latest/download/Scratched-win-x64.zip";

const viewports = [
  ["mobile", { width: 390, height: 844 }],
  ["tablet", { width: 820, height: 1180 }],
  ["desktop", { width: 1440, height: 1000 }],
];

const waitForServer = async () => {
  for (let i = 0; i < 80; i += 1) {
    try {
      const response = await fetch(baseUrl);
      if (response.ok) {
        return;
      }
    } catch {
      // The preview server is still warming up.
    }

    await new Promise((resolveWait) => setTimeout(resolveWait, 250));
  }

  throw new Error(`Timed out waiting for ${baseUrl}.`);
};

const assertVisible = async (page, [name, selector]) => {
  const count = await page.locator(selector).count();
  if (count === 0) {
    throw new Error(`Missing delight moment: ${name} (${selector})`);
  }
};

const assertNoHorizontalOverflow = async (page, name) => {
  const overflow = await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth);
  if (overflow > 2) {
    throw new Error(`${name} viewport has ${overflow}px horizontal overflow`);
  }
};

const exerciseInteractions = async (page) => {
  await page.locator(".hero").hover({ position: { x: 320, y: 220 } });
  await page.locator("#scrub-range").fill("82");
  await page.locator(".lock-control").click();
  await page.locator(".swatches button").nth(2).click();
  await page.locator(".ghost-button").click();
  await page.locator(".provider-toggle button").nth(1).click();
  await page.locator("#recovery-search").fill('label:"Scratched/Undo/2026-06-25/run-qa"');
  await page.locator(".recover-controls button").click();
};

await mkdir(artifacts, { recursive: true });

const server = await vitePreview({
  root,
  preview: {
    host: "127.0.0.1",
    port: requestedPort,
    strictPort: requestedPort !== 0,
  },
});
baseUrl = server.resolvedUrls?.local[0] ?? `http://127.0.0.1:${requestedPort}/`;

let browser;

try {
  await waitForServer();
  browser = await chromium.launch();

  for (const [name, viewport] of viewports) {
    const page = await browser.newPage({ viewport });
    await page.goto(baseUrl, { waitUntil: "networkidle" });
    await page.locator("h1", { hasText: "Scratched" }).waitFor();

    for (const moment of moments) {
      await assertVisible(page, moment);
    }

    if ((await page.locator(`a[href="${repoUrl}"]`).count()) === 0) {
      throw new Error("Missing GitHub repository link");
    }

    if ((await page.locator(`a[href="${downloadUrl}"]`).count()) === 0) {
      throw new Error("Missing Windows download link");
    }

    await assertNoHorizontalOverflow(page, name);

    if (name === "desktop") {
      await page.keyboard.press("Tab");
      const focused = await page.evaluate(() => document.activeElement?.classList.contains("skip-link"));
      if (!focused) {
        throw new Error("Keyboard focus did not land on the skip link from the initial page state");
      }

      await exerciseInteractions(page);
    }

    await page.locator(".cta-section").scrollIntoViewIfNeeded();
    await page.waitForTimeout(350);

    await page.screenshot({
      path: resolve(artifacts, `landing-${name}.png`),
      fullPage: true,
      animations: "disabled",
    });

    await page.close();
  }

  console.log(`Landing QA passed. Screenshots: ${artifacts}`);
} finally {
  if (browser) {
    await browser.close();
  }

  await new Promise((resolveClose, rejectClose) => {
    server.httpServer.close((error) => (error ? rejectClose(error) : resolveClose()));
  });
}

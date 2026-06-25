# Publishing The Landing Page

The local URL `http://127.0.0.1:4177/` only works on this Windows machine. `127.0.0.1` is the loopback address, so a friend cannot open that URL from their computer.

The repo is ready for GitHub Pages. The landing site is built from `landing/` and published from a `gh-pages` branch containing the static `landing/dist` files.

## Publish With GitHub Pages

1. Create a GitHub repository and push this repo to it.
2. On GitHub, open the repository settings.
3. Build the landing page with `npm run build` from `landing/`.
4. Push the built `landing/dist` files to the `gh-pages` branch.
5. In GitHub repository settings, go to `Pages`.
6. Set `Build and deployment` to `Deploy from a branch`.
7. Set the branch to `gh-pages` and folder to `/`.
8. Share the Pages URL GitHub reports.

For a repository named `scratched`, the public URL will usually look like:

```text
https://<your-github-user>.github.io/scratched/
```

## Public Repo Option

If you want this code repository public on GitHub, this machine is already authenticated with the GitHub CLI. From the repo root:

```powershell
gh repo create scratched --public --source . --remote origin --push
```

If you want the app source private but still want an easy public landing page, create a separate public repo just for the built `landing/dist` output or use a paid GitHub plan that supports Pages from private repositories.

## Alternatives

- `ngrok` or Cloudflare Tunnel can temporarily expose the local preview URL for quick review.
- Netlify, Vercel, and Cloudflare Pages can also publish the `landing/` folder directly.

import type {LoadContext, Plugin} from '@docusaurus/types';

// Reads ClassConsole's releases from GitHub when the site is built and adds the /releases page.
// The site is rebuilt after each release (see .github/workflows/website.yml), so the page stays up to date without
// visitors calling the GitHub API themselves.

const repository = 'FraserGlynn/ClassConsole';

export type ReleaseDownload = {
  name: string;
  label: string;
  url: string;
  size: string;
};

export type Release = {
  name: string;
  tag: string;
  url: string;
  date: string;
  prerelease: boolean;
  notesHtml: string;
  downloads: ReleaseDownload[];
};

type GitHubAsset = {
  name: string;
  size: number;
  browser_download_url: string;
};

type GitHubRelease = {
  name: string | null;
  tag_name: string;
  html_url: string;
  draft: boolean;
  prerelease: boolean;
  published_at: string | null;
  body_html?: string;
  assets: GitHubAsset[];
};

// Only the files people download themselves. The others (nupkg, RELEASES, releases.win.json) are for Velopack's updates.
const downloadLabels: [RegExp, string][] = [
  [/-Setup\.exe$/i, 'Installer'],
  [/-Portable\.zip$/i, 'Portable'],
];

async function fetchReleases(): Promise<GitHubRelease[]> {
  const headers: Record<string, string> = {
    // Asks GitHub for the notes as HTML as well as markdown, so the site doesn't need its own markdown renderer
    Accept: 'application/vnd.github.full+json',
    'X-GitHub-Api-Version': '2022-11-28',
  };

  // The workflow passes its token to avoid GitHub's limit for anonymous requests. Builds on your own machine work without one.
  if (process.env.GITHUB_TOKEN) {
    headers.Authorization = `Bearer ${process.env.GITHUB_TOKEN}`;
  }

  const releases: GitHubRelease[] = [];

  for (let page = 1; ; page++) {
    const response = await fetch(`https://api.github.com/repos/${repository}/releases?per_page=100&page=${page}`, {headers});

    if (response.ok === false) {
      throw new Error(`GitHub returned ${response.status} ${response.statusText} when listing releases`);
    }

    const batch = (await response.json()) as GitHubRelease[];
    releases.push(...batch);

    if (batch.length < 100) {
      return releases;
    }
  }
}

// GitHub's HTML links images uploaded to release notes through signed URLs that stop working after 5 minutes,
// e.g. https://private-user-images.githubusercontent.com/37523998/723927499-<id>.gif?jwt=...
// This swaps them for the permanent link the notes were written with, which redirects to a fresh copy each time.
const expiringImageUrl = /https:\/\/private-user-images\.githubusercontent\.com\/\d+\/\d+-([0-9a-f-]{36})\.\w+\?[^"'\s]*/g;

function usePermanentImageUrls(html: string): string {
  return html.replace(expiringImageUrl, 'https://github.com/user-attachments/assets/$1');
}

function formatSize(bytes: number): string {
  return `${(bytes / 1024 / 1024).toFixed(1)} MB`;
}

// Formatted here rather than in the browser, so the date is the same wherever the page is viewed
function formatDate(isoDate: string): string {
  return new Date(isoDate).toLocaleDateString('en-GB', {day: 'numeric', month: 'long', year: 'numeric', timeZone: 'UTC'});
}

function toRelease(release: GitHubRelease): Release {
  const downloads: ReleaseDownload[] = [];

  for (const [pattern, label] of downloadLabels) {
    const asset = release.assets.find((a) => pattern.test(a.name));

    if (asset) {
      downloads.push({name: asset.name, label, url: asset.browser_download_url, size: formatSize(asset.size)});
    }
  }

  return {
    name: release.name || release.tag_name,
    tag: release.tag_name,
    url: release.html_url,
    date: formatDate(release.published_at!),
    prerelease: release.prerelease,
    notesHtml: usePermanentImageUrls(release.body_html ?? ''),
    downloads,
  };
}

export default function githubReleases(context: LoadContext): Plugin<Release[]> {
  return {
    name: 'github-releases',

    async loadContent() {
      let releases: GitHubRelease[];

      try {
        releases = await fetchReleases();
      } catch (error) {
        // A deployed site should never lose its release history, so the workflow's build fails instead.
        // On your own machine (e.g. offline) the page is just left empty.
        if (process.env.CI) {
          throw error;
        }

        console.warn(`[github-releases] Couldn't read releases, so the releases page will be empty: ${error}`);
        return [];
      }

      return releases
        .filter((r) => r.draft === false && r.published_at)
        .sort((a, b) => b.published_at!.localeCompare(a.published_at!))
        .map(toRelease);
    },

    async contentLoaded({content, actions}) {
      const releasesPath = await actions.createData('releases.json', JSON.stringify(content));

      actions.addRoute({
        path: `${context.baseUrl}releases`,
        component: '@site/src/components/ReleaseHistory',
        modules: {releases: releasesPath},
        exact: true,
      });
    },
  };
}

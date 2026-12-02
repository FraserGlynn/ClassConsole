import type {Config} from '@docusaurus/types';
import type * as Preset from '@docusaurus/preset-classic';

// This runs in Node.js at build time, so no browser APIs or JSX here

const repositoryUrl = 'https://github.com/FraserGlynn/ClassConsole';

const config: Config = {
  title: 'ClassConsole',
  tagline: 'An admin tool for Google Classroom. Search, edit, archive or delete every classroom in your Google Workspace tenant, one at a time or in bulk.',
  favicon: 'classconsole.ico',

  future: {
    v4: true,
  },

  // The site has its own custom domain, so it's served from the root rather than /ClassConsole/.
  // That stays true even if a fraserglynn.github.io user site is added later, as a project's custom domain takes priority.
  url: 'https://classconsole.fraserglynn.co.uk',
  baseUrl: '/',
  trailingSlash: false,

  organizationName: 'FraserGlynn',
  projectName: 'ClassConsole',

  onBrokenLinks: 'throw',

  // Images are shared with the README rather than copied, so they're only kept in one place.
  // Files in each folder are served from the root of the site, e.g. docs/images/screenshots/filtered.png is /screenshots/filtered.png
  staticDirectories: ['static', '../docs/images', '../ClassConsole/Assets'],

  i18n: {
    defaultLocale: 'en-GB',
    locales: ['en-GB'],
  },

  plugins: ['./plugins/github-releases.ts'],

  presets: [
    [
      'classic',
      {
        docs: {
          sidebarPath: './sidebars.ts',
        },
        blog: false,
        theme: {
          customCss: './src/css/custom.css',
        },
      } satisfies Preset.Options,
    ],
  ],

  themeConfig: {
    image: 'screenshots/classroom-list.png',
    colorMode: {
      respectPrefersColorScheme: true,
    },
    navbar: {
      title: 'ClassConsole',
      logo: {
        alt: '',
        src: 'classconsole.svg',
      },
      items: [
        {
          type: 'docSidebar',
          sidebarId: 'setupSidebar',
          position: 'left',
          label: 'Setup guide',
        },
        {to: '/releases', label: 'Releases', position: 'left'},
        {
          href: `${repositoryUrl}/releases/latest/download/ClassConsole-win-Setup.exe`,
          label: 'Download',
          position: 'right',
          className: 'navbar-download',
        },
        {
          href: repositoryUrl,
          label: 'GitHub',
          position: 'right',
        },
      ],
    },
    footer: {
      links: [
        {
          title: 'ClassConsole',
          items: [
            {label: 'Setup guide', to: '/docs/setup'},
            {label: 'Releases', to: '/releases'},
            {label: 'Privacy policy', to: '/privacy'},
          ],
        },
        {
          title: 'More',
          items: [
            {label: 'GitHub', href: repositoryUrl},
            {label: 'Report an issue', href: `${repositoryUrl}/issues`},
          ],
        },
      ],
      copyright: '<br />Made by <a href="https://fraserglynn.co.uk">Fraser Glynn</a>.<br />ClassConsole is released under the MIT License. It isn\'t affiliated with or endorsed by Google.<br />Google Classroom and Google Workspace are trademarks of Google LLC.'
    },
  } satisfies Preset.ThemeConfig,
};

export default config;

import type {ReactNode} from 'react';
import Link from '@docusaurus/Link';
import useBaseUrl from '@docusaurus/useBaseUrl';
import useDocusaurusContext from '@docusaurus/useDocusaurusContext';
import Layout from '@theme/Layout';
import Heading from '@theme/Heading';
import styles from './index.module.css';

const repositoryUrl = 'https://github.com/FraserGlynn/ClassConsole';

// The same screenshots as the README, in docs/images/screenshots
const screenshots = [
  {file: 'search-suggestions.png', caption: 'Search by name or section'},
  {file: 'filtered.png', caption: 'Filter the list'},
  {file: 'bulk-selection.png', caption: 'Select classrooms to act on in bulk'},
  {file: 'bulk-edit.png', caption: 'Edit many classrooms at once'},
  {file: 'classroom-details.png', caption: "View and edit a classroom's details"},
  {file: 'classroom-people.png', caption: 'Manage teachers and students'},
];

function Hero(): ReactNode {
  const {siteConfig} = useDocusaurusContext();

  return (
    <header className={styles.hero}>
      <div className="container">
        <img className={styles.logo} src={useBaseUrl('/classconsole.svg')} alt="" width={128} height={128} />
        <Heading as="h1" className={styles.title}>
          {siteConfig.title}
        </Heading>
        <p className={styles.tagline}>{siteConfig.tagline}</p>
        <div className={styles.buttons}>
          <Link className="button button--primary button--lg" href={`${repositoryUrl}/releases/latest/download/ClassConsole-win-Setup.exe`}>
            Download for Windows
          </Link>
          <Link className="button button--secondary button--lg" to="/docs/setup">
            Setup guide
          </Link>
        </div>
        <img
          className={styles.mainScreenshot}
          src={useBaseUrl('/screenshots/classroom-list.png')}
          alt="ClassConsole listing classrooms"
        />
      </div>
    </header>
  );
}

function Screenshots(): ReactNode {
  const screenshotsUrl = useBaseUrl('/screenshots');

  return (
    <section className="container margin-vert--xl">
      <div className={styles.screenshots}>
        {screenshots.map((screenshot) => (
          <figure key={screenshot.file} className={styles.screenshot}>
            <img src={`${screenshotsUrl}/${screenshot.file}`} alt={screenshot.caption} loading="lazy" />
            <figcaption>{screenshot.caption}</figcaption>
          </figure>
        ))}
      </div>
    </section>
  );
}

export default function Home(): ReactNode {
  const {siteConfig} = useDocusaurusContext();

  return (
    <Layout description={siteConfig.tagline}>
      <Hero />
      <main>
        <Screenshots />
      </main>
    </Layout>
  );
}

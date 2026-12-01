import type {ReactNode} from 'react';
import Layout from '@theme/Layout';
import Heading from '@theme/Heading';
import type {Release} from '../../../plugins/github-releases';
import styles from './styles.module.css';

const allReleasesUrl = 'https://github.com/FraserGlynn/ClassConsole/releases';

type Props = {
  releases: Release[];
};

function ReleaseEntry({release}: {release: Release}): ReactNode {
  return (
    <article className={styles.release}>
      <header className={styles.header}>
        <Heading as="h2" id={release.tag} className={styles.name}>
          {release.name}
        </Heading>
        {release.prerelease && <span className="badge badge--warning">Pre-release</span>}
        <time className={styles.date}>{release.date}</time>
      </header>

      {release.notesHtml ? (
        // The notes are GitHub's own HTML rendering of the release notes, written by us
        <div className={styles.notes} dangerouslySetInnerHTML={{__html: release.notesHtml}} />
      ) : (
        <p className={styles.noNotes}>No release notes.</p>
      )}

      <div className={styles.downloads}>
        {release.downloads.map((download) => (
          <a key={download.name} className="button button--primary button--sm" href={download.url}>
            {download.label} <span className={styles.size}>({download.size})</span>
          </a>
        ))}
        <a className="button button--secondary button--sm" href={release.url}>
          View on GitHub
        </a>
      </div>
    </article>
  );
}

export default function ReleaseHistory({releases}: Props): ReactNode {
  return (
    <Layout title="Releases" description="Every ClassConsole release, with its notes and downloads.">
      <main className="container margin-vert--xl">
        <Heading as="h1">Releases</Heading>
        <p>
          ClassConsole updates itself, so you only need these if you're installing it for the first time or want an
          older version. The installer supports automatic updates; the portable version doesn't.
        </p>

        {releases.length === 0 ? (
          <p>
            The release history couldn't be loaded. See the <a href={allReleasesUrl}>releases on GitHub</a>.
          </p>
        ) : (
          releases.map((release) => <ReleaseEntry key={release.tag} release={release} />)
        )}
      </main>
    </Layout>
  );
}

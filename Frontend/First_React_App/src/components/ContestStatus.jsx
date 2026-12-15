import { contestPhase, countdown } from '../services/contestsView.js';
import styles from '../pages/ContestsPage.module.css';

export default function ContestStatus({ contest, now }) {
  return <span className={styles.statusGroup}><span className={styles.miniBadge}>{contestPhase(contest, now)}</span>{countdown(contest, now) && <span className={styles.countdown}>{countdown(contest, now)}</span>}</span>;
}

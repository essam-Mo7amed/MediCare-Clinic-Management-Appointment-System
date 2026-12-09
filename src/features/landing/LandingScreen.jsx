import { useNavigate } from 'react-router-dom';
import BookingPreview from './BookingPreview.jsx';
import LandingHeader from './LandingHeader.jsx';
import HeroSection from './HeroSection.jsx';
import styles from './LandingScreen.module.css';

export default function LandingScreen() {
  const navigate = useNavigate();
  return (
    <div className={styles.page}>
      <LandingHeader />
      <main>
        <HeroSection
          bookingPreview={<BookingPreview />}
          onBookVisit={() => navigate('/directory')}
          onChooseRole={() => navigate('/access')}
        />
      </main>
    </div>
  );
}

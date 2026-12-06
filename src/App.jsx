import { HashRouter, Link, Route, Routes } from 'react-router-dom';

function WelcomeScreen() {
  return (
    <main className="welcome container py-5">
      <header className="d-flex align-items-center gap-3 mb-5">
        <span className="welcome-mark" aria-hidden="true">
          M
        </span>
        <div>
          <p className="mb-0 fw-bold">MediCare</p>
          <p className="mb-0 text-secondary">Care, made clearer</p>
        </div>
      </header>
      <section className="welcome-copy" aria-labelledby="welcome-title">
        <p className="text-uppercase fw-semibold small">A local clinic workflow demo</p>
        <h1 id="welcome-title" className="display-3 fw-bold">
          See a doctor. Not a waiting room.
        </h1>
        <p className="lead">
          The React application scaffold is ready. All future examples remain synthetic and local.
        </p>
        <Link className="btn btn-primary btn-lg" to="/patient">
          Explore the demo
        </Link>
      </section>
    </main>
  );
}

function DemoRoute() {
  return (
    <main className="container py-5">
      <h1>Patient workspace</h1>
      <p>This route is a scaffold for the role-based demo screens.</p>
      <Link to="/">Back to welcome</Link>
    </main>
  );
}

export default function App() {
  return (
    <HashRouter>
      <Routes>
        <Route path="/" element={<WelcomeScreen />} />
        <Route path="/patient" element={<DemoRoute />} />
        <Route path="*" element={<WelcomeScreen />} />
      </Routes>
    </HashRouter>
  );
}
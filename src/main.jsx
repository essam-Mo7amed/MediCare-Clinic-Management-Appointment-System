import React from 'react';
import ReactDOM from 'react-dom/client';
import '@fontsource-variable/bricolage-grotesque';
import '@fontsource/cairo/400.css';
import '@fontsource/cairo/500.css';
import '@fontsource/cairo/600.css';
import '@fontsource/cairo/700.css';
import 'bootstrap/dist/css/bootstrap.min.css';
import './styles/tokens.css';
import './styles/bootstrap-overrides.css';
import './styles/motion.css';
import './styles/print.css';
import App from '@/App.jsx';
import { DemoProvider } from '@/app/DemoProvider.jsx';
import { ToastProvider } from '@/app/ToastProvider.jsx';
import { ThemeProvider } from '@/app/ThemeContext.jsx';
import ToastHost from '@/components/ui/ToastHost.jsx';

ReactDOM.createRoot(document.getElementById('root')).render(
  <React.StrictMode>
    <ThemeProvider>
      <DemoProvider>
        <ToastProvider>
          <App />
          <ToastHost />
        </ToastProvider>
      </DemoProvider>
    </ThemeProvider>
  </React.StrictMode>,
);

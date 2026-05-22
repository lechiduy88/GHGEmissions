import { defineConfig, loadEnv } from 'vite'
import react from '@vitejs/plugin-react'

// https://vite.dev/config/
export default defineConfig(({ mode }) => {
  // Load environment variables for the current mode (development/production)
  const env = loadEnv(mode, process.cwd(), '');
  
  // Extract target origin from VITE_API_BASE_URL (fallback to localhost if not specified)
  const apiBaseUrl = env.VITE_API_BASE_URL || 'http://localhost:11142/api';
  let apiTarget = 'http://localhost:11142';
  
  try {
    const url = new URL(apiBaseUrl);
    // Use the origin (protocol + host + port) as the proxy target
    apiTarget = url.origin;
  } catch (error) {
    console.warn(`Invalid VITE_API_BASE_URL "${apiBaseUrl}", falling back to origin.`, error);
  }

  return {
    plugins: [
      react({
        babel: {
          plugins: [['babel-plugin-react-compiler']],
        },
      }),
    ],
    server: {
      host: '0.0.0.0',
      port: 5198,
      proxy: {
        '/api': {
          target: apiTarget,
          changeOrigin: true,
          secure: false,
        },
      },
    },
  };
})

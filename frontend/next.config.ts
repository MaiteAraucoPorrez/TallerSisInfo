import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  allowedDevOrigins: ['192.168.56.1'],
  async redirects() {
    return [{ source: "/ia", destination: "/recomendaciones", permanent: false }];
  },
};

export default nextConfig;

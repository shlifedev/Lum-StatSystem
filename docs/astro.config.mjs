import { defineConfig } from 'astro/config';
import starlight from '@astrojs/starlight';

export default defineConfig({
  devToolbar: { enabled: false },
  integrations: [
    starlight({
      title: 'Lumera StatSystem',
      favicon: '/mark.svg',
      expressiveCode: { defaultProps: { wrap: true } },
      locales: {
        root: { label: 'English', lang: 'en' },
        ko: { label: '한국어', lang: 'ko' },
      },
      customCss: ['./src/styles/theme.css'],
      sidebar: [
        {
          label: 'Getting started',
          translations: { ko: '시작하기' },
          items: [{ slug: '' }],
        },
        {
          label: 'Guides',
          translations: { ko: '가이드' },
          items: [{ autogenerate: { directory: 'guides' } }],
        },
      ],
    }),
  ],
});

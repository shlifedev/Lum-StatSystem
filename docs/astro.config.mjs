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
        { label: 'Getting started', translations: { ko: '시작하기' }, items: [{ slug: '' }, { slug: 'start/installation' }, { slug: 'start/first-stat' }] },
        { label: 'Core concepts', translations: { ko: '핵심 개념' }, items: [{ slug: 'concepts/definitions' }, { slug: 'concepts/registry' }, { slug: 'concepts/collections' }] },
        { label: 'Modifiers', translations: { ko: 'Modifier' }, items: [{ slug: 'guides/modifiers' }, { slug: 'modifiers/operations' }, { slug: 'modifiers/stacking' }] },
        { label: 'Simulation', translations: { ko: '미리보기' }, items: [{ slug: 'simulation/preview' }, { slug: 'simulation/breakdown' }] },
        { label: 'Unity Editor', translations: { ko: 'Unity 에디터' }, items: [{ slug: 'guides/stat-graph' }, { slug: 'editor/simulation' }, { slug: 'editor/data-sources' }] },
        { label: 'Recipes', translations: { ko: '실전 예제' }, items: [{ slug: 'recipes/character' }] },
        { label: 'Advanced', translations: { ko: '고급 주제' }, items: [{ slug: 'advanced/performance' }, { slug: 'advanced/save-load' }] },
      ],
    }),
  ],
});

import { defineConfig } from 'astro/config';
import starlight from '@astrojs/starlight';

export default defineConfig({
  site: 'https://shlifedev.github.io',
  base: '/Lum-StatSystem/',
  trailingSlash: 'always',
  devToolbar: { enabled: false },
  integrations: [
    starlight({
      title: 'Lumera StatSystem',
      favicon: '/mark.svg',
      locales: {
        root: { label: 'English', lang: 'en' },
        ko: { label: '한국어', lang: 'ko' },
      },
      customCss: [
        'pretendard/dist/web/variable/pretendardvariable-dynamic-subset.css',
        './src/styles/theme.css',
      ],
      // Dark only, so the Stat Graph diagrams sit on one consistent background.
      components: {
        ThemeProvider: './src/components/ThemeProvider.astro',
        ThemeSelect: './src/components/ThemeSelect.astro',
      },
      expressiveCode: {
        themes: ['dark-plus'],
        useStarlightUiThemeColors: false,
        defaultProps: { wrap: true },
        styleOverrides: {
          borderRadius: '10px',
          borderColor: '#262626',
          codeFontSize: '0.8rem',
          codeLineHeight: '1.7',
          codePaddingBlock: '1rem',
          codePaddingInline: '1.1rem',
          codeBackground: '#151515',
          frames: {
            frameBoxShadowCssValue: 'none',
            editorTabBarBackground: '#151515',
            editorTabBarBorderBottomColor: '#262626',
            editorActiveTabBackground: '#151515',
            editorActiveTabForeground: '#c4c4c4',
            editorActiveTabIndicatorTopColor: 'transparent',
            editorActiveTabIndicatorBottomColor: '#6eb3f2',
            editorBackground: '#151515',
            terminalBackground: '#151515',
            terminalTitlebarBackground: '#151515',
            terminalTitlebarBorderBottomColor: '#262626',
          },
        },
      },
      sidebar: [
        {
          label: 'Start',
          translations: { ko: '시작하기' },
          items: [
            { slug: '' },
            { slug: 'start/installation' },
            { slug: 'start/quick-start' },
            { slug: 'start/performance' },
          ],
        },
        {
          label: 'Guides',
          translations: { ko: '가이드' },
          items: [
            { slug: 'guides/numbers' },
            { slug: 'guides/stats' },
            { slug: 'guides/modifiers' },
            { slug: 'guides/sources' },
            { slug: 'guides/preview' },
            { slug: 'guides/save-load' },
          ],
        },
        { label: 'Unity Editor', translations: { ko: 'Unity 에디터' }, items: [{ slug: 'guides/stat-graph' }] },
        { label: 'Reference', translations: { ko: '참조' }, items: [{ slug: 'reference/api' }] },
      ],
    }),
  ],
});

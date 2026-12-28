import fs from 'node:fs'
import path from 'node:path'
import { defineConfig } from 'vitepress'
import { withMermaid } from 'vitepress-plugin-mermaid'

const { sidebar, nav } = JSON.parse(fs.readFileSync(path.resolve(import.meta.dirname, '../sidebar.json'), 'utf8'))
const base = process.env.DOCS_BASE ?? '/interview-preparation-challenges/'

// Теги, которые в тексте материалов действительно означают HTML. Всё остальное
// вида <T> — это код без обратных кавычек, и Vue на нём упал бы.
const htmlTags = /^<\/?(details|summary|br|sub|sup|kbd|b|i|em|strong|code|u|s|p|a|img|table|thead|tbody|tr|td|th|ul|ol|li|div|span)\b|^<!--/i

export default withMermaid(
  defineConfig({
    title: 'Подготовка к собеседованию',
    description: 'Задачи, учебники и тренировки для технических собеседований',
    lang: 'ru',
    base,
    srcDir: 'content',
    cleanUrls: true,
    // Ссылки на локальные сервисы из инструкций; остальные битые ссылки ломают сборку.
    ignoreDeadLinks: 'localhostLinks',
    metaChunk: true,
    head: [['link', { rel: 'icon', type: 'image/svg+xml', href: `${base}favicon.svg` }]],
    markdown: {
      // Те же id заголовков, что на GitHub: ссылки `file.md#раздел` работают в обоих местах.
      anchor: {
        slugify: (s: string) => s.trim().toLowerCase().replace(/[^\p{L}\p{N}\p{M} _-]/gu, '').replace(/ /g, '-'),
      },
      config(md) {
        for (const rule of ['html_inline', 'html_block'] as const) {
          const render = md.renderer.rules[rule]!
          md.renderer.rules[rule] = (tokens, idx, ...rest) =>
            htmlTags.test(tokens[idx].content.trim()) ? render(tokens, idx, ...rest) : md.utils.escapeHtml(tokens[idx].content)
        }
        // `{{ ... }}` вне блоков кода (шаблоны Go, интерполяция C#) — не выражение Vue.
        const text = md.renderer.rules.text!
        md.renderer.rules.text = (...args) => text(...args).replaceAll('{{', '&#123;&#123;')
        const inline = md.renderer.rules.code_inline!
        md.renderer.rules.code_inline = (...args) => inline(...args).replace(/^<code/, '<code v-pre')
      },
    },
    themeConfig: {
      nav,
      sidebar,
      // Короткое имя в шапке: на планшете длинное выталкивает меню за край.
      siteTitle: 'Собесы',
      outline: { level: [2, 3], label: 'На этой странице' },
      docFooter: { prev: 'Назад', next: 'Дальше' },
      darkModeSwitchLabel: 'Тема',
      sidebarMenuLabel: 'Меню',
      returnToTopLabel: 'Наверх',
      logo: '/favicon.svg',
      socialLinks: [{ icon: 'github', link: 'https://github.com/petelinmn/interview-preparation-challenges' }],
      search: {
        provider: 'local',
        options: {
          translations: {
            button: { buttonText: 'Поиск', buttonAriaLabel: 'Поиск' },
            modal: {
              noResultsText: 'Ничего не найдено',
              resetButtonTitle: 'Сбросить',
              footer: { selectText: 'выбрать', navigateText: 'перейти', closeText: 'закрыть' },
            },
          },
        },
      },
    },
    vite: { optimizeDeps: { include: ['mermaid'] } },
    mermaid: {},
  }),
)

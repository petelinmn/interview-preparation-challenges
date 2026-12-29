// Собирает из репозитория страницы сайта в site/content/ и боковое меню в site/sidebar.json.
// Исходные файлы не меняются: README и уроки копируются с переписанными ссылками,
// для задач из исходников (.cs, .go, .rs, .py, .yaml) генерируются страницы.
import { execFileSync } from 'node:child_process'
import fs from 'node:fs'
import path from 'node:path'

const site = import.meta.dirname
const root = path.resolve(site, '..')
const out = path.join(site, 'content')
const repoUrl = 'https://github.com/petelinmn/interview-preparation-challenges'
const base = process.env.DOCS_BASE ?? '/interview-preparation-challenges/'

// Только файлы под контролем git: личные заметки и артефакты сборки на сайт не попадут.
const files = execFileSync('git', ['ls-files', '-z'], { cwd: root, encoding: 'utf8' })
  .split('\0')
  .filter((f) => f && !f.startsWith('site/') && fs.existsSync(path.join(root, f)))
const tracked = new Set(files)
const read = (f) => fs.readFileSync(path.join(root, f), 'utf8').replace(/^﻿/, '').replace(/\r\n/g, '\n')
const under = (dir) => files.filter((f) => f.startsWith(dir + '/'))
const childDirs = (dir, pattern) =>
  [...new Set(under(dir).map((f) => f.slice(dir.length + 1)).filter((f) => f.includes('/')).map((f) => f.split('/')[0]))]
    .filter((d) => pattern.test(d))
    .sort((a, b) => a.localeCompare(b, 'en', { numeric: true }))
    .map((d) => `${dir}/${d}`)

const escapeHtml = (s) => s.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;')

/** page -> { source, body }; page — путь без расширения: "golang/tutorial/index". */
const pages = new Map()
/** путь в репозитории (файл или папка) -> адрес страницы на сайте */
const links = new Map()

const url = (page) => '/' + page.replace(/(^|\/)index$/, '$1')

function addPage(page, source, body) {
  pages.set(page, { source, body })
}

const heading = (body, fallback) => body.match(/^# (.+)$/m)?.[1].replace(/`/g, '') ?? fallback

function fence(code, lang, extra = '') {
  const longest = Math.max(2, ...[...code.matchAll(/`+/g)].map((m) => m[0].length))
  const ticks = '`'.repeat(longest + 1)
  return `${ticks}${lang}${extra}\n${code.replace(/\n+$/, '')}\n${ticks}\n`
}

const languages = { cs: 'csharp', go: 'go', rs: 'rust', py: 'python', yaml: 'yaml', sh: 'bash' }
const source = (f, extra) => fence(read(f), languages[f.split('.').pop()] ?? '', extra)

const spoiler = (title, content) => `<details>\n<summary>${title}</summary>\n\n${content}\n</details>\n`

/** Блок файлов: если файл один, без подзаголовка с именем. */
const codeFiles = (list, extra) =>
  list.map((f) => (list.length > 1 ? `**${path.basename(f)}**\n\n` : '') + source(f, extra)).join('\n')

const githubLine = (dir) => `[Открыть папку на GitHub](${repoUrl}/tree/main/${dir})\n`

// ---------------------------------------------------------------- .NET-задачи

/**
 * Отделяет верхний комментарий (условие или разбор) от кода: блок `//` или докстринг Python.
 * Комментарий, за которым сразу идёт код без пустой строки, остаётся в коде.
 */
function splitNotes(file) {
  const code = read(file)
  if (file.endsWith('.py')) {
    const m = code.match(/^"""([\s\S]*?)"""\n/)
    return m ? { notes: m[1].trim(), code: code.slice(m[0].length).replace(/^\n+/, '') } : { notes: '', code }
  }
  const lines = code.split('\n')
  const comment = (l) => /^\/\/(?![\/!:]|go:)/.test(l)
  for (let start = 0; start < lines.length; start++) {
    if (!comment(lines[start])) continue
    let end = start
    while (end + 1 < lines.length && comment(lines[end + 1])) end++
    if (end - start < 1 || (lines[end + 1] ?? '').trim() !== '') {
      start = end
      continue
    }
    const notes = lines.slice(start, end + 1).map((l) => l.replace(/^\/\/ ?/, '')).filter((l) => !/^={10,}/.test(l)).join('\n').trim()
    return { notes, code: [...lines.slice(0, start), ...lines.slice(end + 1)].join('\n').replace(/\n{3,}/g, '\n\n') }
  }
  return { notes: '', code }
}

const escapeText = (text) =>
  text.split(/(`[^`]*`)/).map((part, i) =>
    i % 2 ? part : part.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/[\\*_\[\]|~]/g, '\\$&')).join('')

/** Комментарий с переносами по 80 колонок -> обычный текст: абзацы, списки, блоки кода. */
function prose(notes) {
  const blocks = []
  let block = null
  const flush = () => {
    if (block) blocks.push(block)
    block = null
  }
  const start = (type) => {
    if (block?.type !== type) {
      flush()
      block = { type, lines: [], items: [] }
    }
  }
  for (const line of notes.split('\n')) {
    const item = line.match(/^(\s*)([•*-]|\d+\.)\s+(.*)$/)
    const indent = line.length - line.trimStart().length
    if (!line.trim() || /^(РЕШЕНИЕ\s|Задача\s+\d+\b.*:)/.test(line)) flush()
    else if (/^Проверка:/.test(line)) {
      start('code')
      block.lines.push(line.replace(/^Проверка:\s*/, ''))
    } else if (item) {
      start('list')
      block.items.push({ marker: /\d/.test(item[2]) ? item[2] : '-', indent, text: item[3] })
    } else if (block?.type === 'list' && indent > block.items.at(-1).indent) {
      block.items.at(-1).text += ' ' + line.trim()
    } else if (indent >= 4 && block?.type !== 'text') {
      start('code')
      block.lines.push(line.slice(4))
    } else {
      start('text')
      block.lines.push(line.trim())
    }
  }
  flush()

  return blocks.map((b) => {
    if (b.type === 'code') return fence(b.lines.join('\n'), 'text')
    if (b.type === 'text') return escapeText(b.lines.join(' ')).replace(/^#/, '\\#') + '\n'
    const least = Math.min(...b.items.map((i) => i.indent))
    return b.items.map((i) => `${i.indent > least ? '   ' : ''}${i.marker} ${escapeText(i.text)}`).join('\n') + '\n'
  }).join('\n')
}

/** Списки страниц с решениями по разделам: для оглавления и переходов «назад / дальше». */
const solutionSets = new Map()

function addSolution(section, page, title, taskPage, list) {
  const parts = [`# Решение: ${title}\n`, `[← К условию](${url(taskPage)})\n`]
  for (const file of list) {
    const { notes, code } = splitNotes(file)
    if (list.length > 1) parts.push(`## ${path.basename(file)}\n`)
    const level = list.length > 1 ? '###' : '##'
    if (notes) parts.push(`${level} Разбор\n`, prose(notes))
    parts.push(`${level} Код\n`, fence(code, languages[file.split('.').pop()]))
    links.set(file, url(page))
  }
  addPage(page, null, parts.join('\n'))
  if (!solutionSets.has(section)) solutionSets.set(section, [])
  solutionSets.get(section).push({ page, title })
}

const href = (page) => base + url(page).slice(1)
const solutionButton = (page) => `<a class="solution-link" href="${href(page)}">Решение с разбором →</a>\n`

function dotnetTasks() {
  const groups = []
  let section = ''
  for (const line of read('dotnet/README.md').split('\n')) {
    if (line.startsWith('## ')) section = line.slice(3).trim()
    const cells = line.startsWith('|') ? line.split('|').slice(1, -1).map((c) => c.trim()) : []
    if (cells.length < 4 || !/^\d+[a-z]?$/.test(cells[0])) continue

    const num = cells[0]
    const linked = [...line.matchAll(/\]\((src\/[^)]+\.cs)\)/g)].map((m) => 'dotnet/' + m[1])
    const stubs = linked.filter((f) => !f.includes('/Solution/') && tracked.has(f))
    if (!stubs.length) continue
    const solutions = linked.filter((f) => f.includes('/Solution/') && tracked.has(f))
    const difficulty = cells.find((c) => /^(лёгкая|средняя|сложная)$/.test(c))
    const title = cells.slice(1).find((c) => c !== difficulty && !c.includes('](')) ?? `Задача ${num}`
    const about = cells[cells.length - 1]
    const dir = path.posix.dirname(stubs[0])
    const tests = under('dotnet/tests').filter((f) => new RegExp(`/Task${num}_[^/]*Tests\\.cs$`).test(f))
    const review = dir.includes('/CodeReview/')
    const numbered = review ? ':line-numbers' : ''

    const parts = [`# ${num}. ${title}\n`]
    parts.push([difficulty && `**Сложность:** ${difficulty}`, `**Тренирует:** ${about}`].filter(Boolean).join(' · ') + '\n')
    const split = stubs.map(splitNotes)
    for (const s of split) if (s.notes) parts.push('## Условие\n', prose(s.notes))
    parts.push('## Заготовка\n', split.map((s) => fence(s.code, 'csharp', numbered)).join('\n'))
    if (tests.length) parts.push('## Тесты\n', spoiler('Показать тесты', codeFiles(tests)))
    const page = `dotnet/tasks/${num}`
    if (solutions.length) {
      parts.push(solutionButton(`${page}-solution`))
      addSolution('dotnet', `${page}-solution`, `${num}. ${title}`, page, solutions)
    }
    parts.push(githubLine(dir))

    addPage(page, null, parts.join('\n'))
    for (const f of stubs) links.set(f, url(page))
    links.set(dir, url(page))

    let group = groups.find((g) => g.text === section)
    if (!group) groups.push((group = { text: section.replace(/`/g, ''), collapsed: true, items: [] }))
    group.items.push({ text: `${num}. ${title.replace(/`/g, '')}`, link: url(page) })
  }
  return groups
}

// ---------------------------------------------------------- Go, Rust, Python

/** Названия и сложность из таблицы задач в README: ссылка на папку задачи -> строка. */
function taskTable(readme) {
  const rows = new Map()
  const base = path.posix.dirname(readme)
  for (const line of read(readme).split('\n')) {
    const link = line.startsWith('|') && line.match(/\]\(((?:tasks|src)\/[^)/]+)\/[^)]+\)/)
    if (!link) continue
    const cells = line.split('|').slice(1, -1).map((c) => c.trim())
    const difficulty = cells.find((c) => /^(лёгкая|средняя|сложная)$/.test(c))
    const title = cells.slice(1).find((c) => c !== difficulty)?.replace(/^\[([^\]]+)\]\(.*\)$/, '$1')
    rows.set(`${base}/${link[1]}`, { num: cells[0], title, difficulty, about: cells[cells.length - 1] })
  }
  return rows
}

function classify(dir) {
  const all = under(dir).filter((f) => /\.(go|rs|py)$/.test(f))
  const name = (f) => path.basename(f)
  const pick = (test) => all.filter((f) => test(name(f)))
  return {
    types: pick((n) => /^types\.(go|rs)$/.test(n)),
    stub: pick((n) => /^stub\./.test(n)),
    solution: pick((n) => /^solution\./.test(n)),
    demo: pick((n) => /^(demo_test\.go|demo\.rs|test_demo\.py)$/.test(n)),
    tests: pick((n) => (/_test\.go$/.test(n) && n !== 'demo_test.go') || n === 'tests.rs' || (/^test_.*\.py$/.test(n) && n !== 'test_demo.py')),
  }
}

/** Секции страницы с кодом; решение выносится на отдельную страницу. */
function codeSections(f, section, dir, title, asCondition) {
  const parts = []
  if (f.demo.length) parts.push('## Примеры\n', spoiler('Показать примеры', codeFiles(f.demo)))
  if (f.types.length) parts.push('## Общие типы\n', codeFiles(f.types))
  if (f.stub.length) {
    const split = f.stub.map((file) => (asCondition ? splitNotes(file) : { notes: '', code: read(file) }))
    for (const s of split) if (s.notes) parts.push('## Условие\n', prose(s.notes))
    parts.push('## Заготовка\n', f.stub.map((file, i) => fence(split[i].code, languages[file.split('.').pop()])).join('\n'))
  }
  if (f.tests.length) parts.push('## Тесты\n', spoiler('Показать тесты', codeFiles(f.tests)))
  if (f.solution.length) {
    parts.push(solutionButton(`${dir}/solution`))
    addSolution(section, `${dir}/solution`, title, `${dir}/index`, f.solution)
  }
  return parts
}

function linkTaskFiles(dir, f, page) {
  links.set(dir, url(page))
  for (const file of f.stub) links.set(file, url(page))
}

function smallTasks(lang, dirs) {
  const table = taskTable(`${lang}/README.md`)
  const items = dirs.map((dir) => {
    const f = classify(dir)
    const row = table.get(dir) ?? {}
    const title = row.title ?? path.basename(dir)
    const num = row.num ?? path.basename(dir).match(/\d+/)?.[0]
    const page = `${dir}/index`
    const meta = [row.difficulty && `**Сложность:** ${row.difficulty}`, row.about && `**Тренирует:** ${row.about}`]
    addPage(page, null, [`# ${num}. ${title}\n`, meta.filter(Boolean).join(' · ') + '\n', ...codeSections(f, lang, dir, `${num}. ${title}`, true), githubLine(dir)].join('\n'))
    linkTaskFiles(dir, f, page)
    return { order: Number(num), text: `${num}. ${title.replace(/`/g, '')}`, link: url(page) }
  })
  return items.sort((a, b) => a.order - b.order).map(({ text, link }) => ({ text, link }))
}

/** Урок: LESSON.md плюс код урока на той же странице. */
function lessons(dirs, extra) {
  return dirs
    .filter((dir) => tracked.has(`${dir}/LESSON.md`))
    .map((dir) => {
      const lesson = read(`${dir}/LESSON.md`)
      const page = `${dir}/index`
      const f = classify(dir)
      const number = Number(path.basename(dir).match(/\d+/)?.[0])
      const name = heading(lesson, path.basename(dir)).replace(/^(Урок\s*)?\d+[.:]?\s*/, '')
      const body = [lesson, ...(extra ? extra(dir) : codeSections(f, dir.split('/')[0], dir, `урок ${number}. ${name}`, false)), githubLine(dir)].join('\n')
      addPage(page, `${dir}/LESSON.md`, body)
      linkTaskFiles(dir, f, page)
      links.set(`${dir}/LESSON.md`, url(page))
      return { text: `${number}. ${name.replace(/`/g, '')}`, link: url(page) }
    })
}

function kubernetesExtra(dir) {
  const parts = []
  const demo = under(`${dir}/demo`)
  if (demo.length) parts.push('## Примеры (demo)\n', spoiler('Показать манифесты', codeFiles(demo)))
  const exercises = under(`${dir}/exercises`).sort()
  if (exercises.length) parts.push('## Упражнения\n')
  for (const file of exercises) {
    const name = path.basename(file)
    const solution = `${dir}/solutions/${name}`
    parts.push(`### ${name}\n`, source(file))
    if (tracked.has(solution)) parts.push(spoiler(`Решение ${name}`, source(solution)))
  }
  if (tracked.has(`${dir}/check.sh`)) parts.push('## Проверка\n', spoiler('Показать check.sh', source(`${dir}/check.sh`)))
  return parts
}

// ------------------------------------------------------------ обычные страницы

/** Добавляет все markdown-файлы папки, для которых страницы ещё нет; возвращает пункты меню. */
function documents(list) {
  return list
    .filter((f) => tracked.has(f))
    .map((f) => {
      const name = path.posix.basename(f, '.md')
      const dir = path.posix.dirname(f)
      const page = (name.toLowerCase() === 'readme' ? `${dir}/index` : `${dir}/${name}`).replace(/^\.\//, '')
      const body = read(f)
      addPage(page, f, body)
      links.set(f, url(page))
      if (name.toLowerCase() === 'readme') links.set(dir, url(page))
      return { text: heading(body, name), link: url(page) }
    })
}

const markdownIn = (dir) =>
  under(dir).filter((f) => f.endsWith('.md') && path.posix.dirname(f) === dir && !/\/README\.md$/.test(f)).sort()

const overview = (dir) => ({ ...documents([`${dir}/README.md`])[0], text: 'Обзор' })

// ------------------------------------------------------------------- разделы

const sidebar = {}

sidebar['/dotnet/'] = [
  overview('dotnet'),
  { ...documents(['dotnet/src/Diagnostics/README.md'])[0], text: 'Диагностика' },
  ...dotnetTasks(),
]

sidebar['/golang/'] = [
  overview('golang'),
  {
    text: 'Учебник',
    collapsed: false,
    items: [...documents(['golang/tutorial/README.md', 'golang/tutorial/00_setup.md']), ...lessons(childDirs('golang/tutorial', /^\d/))],
  },
  { text: 'Задачи', collapsed: true, items: smallTasks('golang', childDirs('golang/tasks', /./)) },
]

sidebar['/rust/'] = [
  overview('rust'),
  {
    text: 'Учебник',
    collapsed: false,
    items: [...documents(['rust/src/tutorial/README.md']), ...lessons(childDirs('rust/src/tutorial', /^l\d/))],
  },
  { text: 'Задачи', collapsed: true, items: smallTasks('rust', childDirs('rust/src', /^t\d/)) },
]

sidebar['/python/'] = [
  overview('python'),
  {
    text: 'Учебник',
    collapsed: false,
    items: [...documents(['python/tutorial/README.md']), ...lessons(childDirs('python/tutorial', /^l\d/))],
  },
  { text: 'Задачи', collapsed: true, items: smallTasks('python', childDirs('python/tasks', /^t\d/)) },
]

sidebar['/kubernetes/'] = [
  overview('kubernetes'),
  {
    text: 'Учебник',
    collapsed: false,
    items: [...documents(['kubernetes/tutorial/README.md']), ...lessons(childDirs('kubernetes/tutorial', /^l\d/), kubernetesExtra)],
  },
]

sidebar['/postgresql/'] = [
  overview('postgresql'),
  { text: 'Учебник SQL', collapsed: false, items: documents(['postgresql/tutorial/README.md', ...markdownIn('postgresql/tutorial')]) },
  { text: 'Задания', collapsed: false, items: documents(markdownIn('postgresql/exercises')) },
]

sidebar['/system-design/'] = [
  overview('system-design'),
  ...documents(['system-design/cheatsheet-limits.md', 'system-design/_template/my-solution.md']),
  {
    text: 'Задачи',
    collapsed: false,
    items: childDirs('system-design/tasks', /./).map((dir) => {
      const [task] = documents([`${dir}/README.md`])
      const [reference] = documents([`${dir}/reference.md`])
      return { text: task.text, collapsed: true, items: [{ text: 'Условие', link: task.link }, { text: 'Эталон', link: reference.link }] }
    }),
  },
]

sidebar['/theory/'] = [overview('theory'), ...documents(markdownIn('theory'))]
sidebar['/behavioral/'] = [overview('behavioral'), ...documents(markdownIn('behavioral'))]
sidebar['/tracker/'] = [overview('tracker')]
sidebar['/dotnet-microservices/'] = [
  overview('dotnet-microservices'),
  ...documents(markdownIn('dotnet-microservices/docs')),
  { text: 'Сервисы', collapsed: false, items: documents(markdownIn('dotnet-microservices/docs/services')) },
]

// ------------------------------------------------------------------- решения

const plain = (title) => escapeHtml(title.replace(/`/g, ''))

for (const [section, list] of solutionSets) {
  list.forEach(({ page }, i) => {
    const nav = [
      list[i - 1] && `<a href="${href(list[i - 1].page)}">← ${plain(list[i - 1].title)}</a>`,
      list[i + 1] && `<a class="next" href="${href(list[i + 1].page)}">${plain(list[i + 1].title)} →</a>`,
    ].filter(Boolean)
    pages.get(page).body += `\n<div class="solution-nav">${nav.join('')}</div>\n`
  })
  const index = `${section}/solutions`
  addPage(index, null, ['# Все решения\n', ...list.map((s) => `- [${s.title}](${url(s.page)})`), ''].join('\n'))
  sidebar[`/${section}/`].splice(1, 0, { text: 'Все решения', link: url(index) })
}

// ------------------------------------------------------------------- главная

/** Карточки главной берутся из таблицы разделов корневого Readme.md. */
function home() {
  const cards = read('Readme.md').split('\n')
    .map((l) => l.match(/^\| \[([^\]]+?)\/?\]\(([^)]+)\) \| (.+) \|$/))
    .filter(Boolean)
    .map(([, name, link, about]) => ({
      name,
      link: links.get(link.replace(/\/README\.md$/, '')) ?? links.get(link),
      // Название раздела уже в заголовке карточки; обратные кавычки здесь не разбираются.
      about: about.replace(/\[([^\]]+)\]\([^)]+\)/g, '$1').replace(/`/g, '').replace(/^[^:]{1,20}: /, '')
        .replace(/^./, (c) => c.toUpperCase()),
    }))
  const titles = {
    dotnet: 'C# / .NET', postgresql: 'PostgreSQL', golang: 'Go', rust: 'Rust', python: 'Python', kubernetes: 'Kubernetes',
    'dotnet-microservices': 'Микросервисы', theory: 'Теория вслух', behavioral: 'Поведенческое интервью',
    tracker: 'Трекер повторения', 'system-design': 'System Design',
  }
  // JSON — допустимый YAML, поэтому экранировать ничего не нужно.
  const front = {
    layout: 'home',
    hero: {
      name: 'Подготовка к собеседованию',
      tagline: 'Задачи с тестами и решениями, учебники и тренировки по темам',
      actions: [
        { theme: 'brand', text: 'Задачи .NET', link: '/dotnet/' },
        { theme: 'alt', text: 'System Design', link: '/system-design/' },
        { theme: 'alt', text: 'Теория вслух', link: '/theory/' },
      ],
    },
    features: cards.map((c) => ({ title: titles[c.name] ?? c.name, details: c.about, link: c.link })),
  }
  return { cards, body: `---\n${JSON.stringify(front, null, 2)}\n---\n` }
}

// ------------------------------------------------------------------- ссылки

/** Относительная ссылка из markdown-файла -> страница сайта или GitHub. */
function resolve(href, from) {
  if (/^([a-z][a-z0-9+.-]*:|#|\/)/i.test(href)) return href
  const [target, hash] = href.split('#')
  const full = path.posix.normalize(path.posix.join(path.posix.dirname(from), target)).replace(/\/$/, '')
  const page = links.get(full)
  if (page) return hash ? `${page.split('#')[0]}#${hash}` : page
  if (full.startsWith('..') || !fs.existsSync(path.join(root, full))) return href
  const kind = fs.statSync(path.join(root, full)).isDirectory() ? 'tree' : 'blob'
  return `${repoUrl}/${kind}/main/${full}${hash ? '#' + hash : ''}`
}


/** Обрабатывает markdown вне блоков кода. */
function prepare(body, from) {
  let open = null
  return body.split('\n').map((line) => {
    const mark = line.match(/^\s*(`{3,}|~{3,})/)?.[1]
    if (open) {
      if (mark && mark[0] === open[0] && mark.length >= open.length) open = null
      return line
    }
    if (mark) {
      open = mark
      return line
    }
    if (from) line = line.replace(/\]\(([^()\s]+)\)/g, (_, href) => `](${resolve(href, from)})`)
    // Markdown внутри <summary> не разбирается: `Foo<T>` иначе станет незакрытым тегом.
    if (line.includes('<summary>')) line = line.replace(/`([^`]+)`/g, (_, code) => `<code v-pre>${escapeHtml(code)}</code>`)
    return line
  }).join('\n')
}

// --------------------------------------------------------------------- запись

fs.rmSync(out, { recursive: true, force: true })
const { cards, body } = home()
for (const [page, { source: from, body: text }] of pages) {
  const target = path.join(out, page + '.md')
  fs.mkdirSync(path.dirname(target), { recursive: true })
  fs.writeFileSync(target, prepare(text, from))
}
fs.writeFileSync(path.join(out, 'index.md'), body)
fs.cpSync(path.join(site, 'public'), path.join(out, 'public'), { recursive: true })

const nav = cards
  .filter((c) => c.link)
  .map((c) => ({ text: { dotnet: '.NET', golang: 'Go', postgresql: 'PostgreSQL', rust: 'Rust', python: 'Python', kubernetes: 'Kubernetes', theory: 'Теория', 'system-design': 'System Design', behavioral: 'Интервью', tracker: 'Трекер', 'dotnet-microservices': 'Микросервисы' }[c.name] ?? c.name, link: c.link }))
const main = ['.NET', 'System Design', 'Теория']
fs.writeFileSync(path.join(site, 'sidebar.json'), JSON.stringify({
  sidebar,
  nav: [...main.map((t) => nav.find((n) => n.text === t)), { text: 'Ещё', items: nav.filter((n) => !main.includes(n.text)) }],
}, null, 1))

console.log(`Страниц: ${pages.size + 1}`)

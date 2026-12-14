<script lang="ts">
	import { page } from '$app/state';
	import { resolve } from '$app/paths';
	import {
		ArrowLeft01Icon,
		HeadphonesIcon,
		Mic01Icon,
		UserGroupIcon
	} from '@hugeicons/core-free-icons';
	import Icon from '#lib/components/layout/Icon.svelte';
	import DateLabel from '#lib/components/_c_shared/DateLabel.svelte';
	import Feedback from '#lib/components/_c_shared/Feedback.svelte';
	import ScriptLine from '#lib/components/_c_shared/ScriptLine.svelte';
	import Pagination from '#lib/components/_c_shared/Pagination.svelte';
	import BookCover from '#lib/components/_c_pages_shared/BookCover.svelte';
	import RenderCard from '#lib/components/_c_pages_shared/RenderCard.svelte';
	import type { PageProps } from './$types';

	let { data }: PageProps = $props();
	const allowed = $derived(data.user?.emailConfirmed && !data.user.mustChangePassword);
	const work = $derived(data.work.isSuccess ? data.work.data : null);
	const content = $derived(data.content.isSuccess ? data.content.data : null);
	const roleNames = $derived(
		Object.fromEntries(content?.roles.map((role) => [role.id, role.name]) ?? [])
	);
	const fragmentCounts = $derived.by(() => {
		const counts: Record<string, number> = {};
		for (const segment of content?.segments ?? []) {
			for (const fragment of segment.fragments)
				counts[fragment.roleId] = (counts[fragment.roleId] ?? 0) + 1;
		}
		return counts;
	});
	const segmentTitles = $derived(
		Object.fromEntries(content?.segments.map((segment) => [segment.id, segment.title]) ?? [])
	);
	const catalogue = $derived(
		new URLSearchParams(page.url.searchParams.get('catalog') ?? '').toString()
	);
</script>

<svelte:head><title>{work?.title ?? 'Произведение'} — Теремок</title></svelte:head>
<a
	class="back"
	href={catalogue ? resolve(`/(public)/works?${catalogue}`) : resolve('/(public)/works')}
>
	<Icon icon={ArrowLeft01Icon} size={17} /> Библиотека
</a>

{#if work}
	<div class="work-layout">
		<section class="work-intro" aria-labelledby="work-title">
			<h1 id="work-title">{work.title}</h1>
			<p class="author">{work.author}</p>
			<dl class="work-data">
				<div>
					<dt>Опубликовано</dt>
					<dd><DateLabel value={work.publishedAt} /></dd>
				</div>
				{#if content}
					<div>
						<dt>Роли</dt>
						<dd>{content.roles.length}</dd>
					</div>
					<div>
						<dt>Реплики</dt>
						<dd>
							{Object.values(fragmentCounts).reduce(
								(total, count) => total + count,
								0
							)}
						</dd>
					</div>
				{/if}
			</dl>
			{#if work.description}<p class="description">{work.description}</p>{/if}
		</section>
		<aside class="work-aside" aria-label="Действия с произведением">
			<BookCover title={work.title} author={work.author} large />
			{#if allowed}
				{#if content?.roles.length}
					<a class="button" href="#roles">
						<Icon icon={Mic01Icon} size={18} /> Выбрать роль
					</a>
				{/if}
				<a
					class="button secondary"
					href={resolve('/(app)/works/[workId]/assemble', { workId: data.workId })}
				>
					<Icon icon={HeadphonesIcon} size={18} /> Собрать озвучку
				</a>
			{:else if data.user}
				<a class="link account-link" href={resolve('/(app)/account')}>
					{data.user.mustChangePassword ? 'Сменить пароль' : 'Подтвердить почту'}, чтобы
					записывать и собирать озвучки
				</a>
			{:else}
				<a
					class="button secondary"
					href={resolve(
						`/(auth)/login?returnTo=${encodeURIComponent(page.url.pathname + page.url.search)}`
					)}
				>
					Войти для озвучивания
				</a>
			{/if}
		</aside>

		<div class="work-main">
			<section class="panel stack" id="renders" aria-labelledby="renders-heading">
				<h2 id="renders-heading">Озвучки</h2>
				{#if !data.renders.isSuccess}
					<Feedback errs={data.renders.errs} />
				{:else}
					{#each data.renders.data.items as render (render.id)}
						<RenderCard {render} {segmentTitles} showStatus={false} />
					{:else}
						<p class="muted">Это произведение ещё не озвучили.</p>
					{/each}
					<Pagination
						total={data.renders.data.total}
						offset={data.offset}
						url={page.url}
					/>
				{/if}
			</section>

			{#if content}
				<section class="panel stack" id="roles" aria-labelledby="roles-heading">
					<h2 id="roles-heading">Роли</h2>
					<ul class="list role-list">
						{#each content.roles as role (role.id)}
							<li class="role-row row">
								<div class="role-name row">
									<span class="role-icon">
										<Icon icon={UserGroupIcon} size={18} />
									</span>
									<div>
										<h3>{role.name}</h3>
										<span class="muted">
											Реплик · {fragmentCounts[role.id] ?? 0}
										</span>
									</div>
								</div>
								{#if allowed}
									<a
										class="button secondary"
										href={resolve('/(app)/studio/[workId]/[roleId]', {
											workId: data.workId,
											roleId: role.id
										})}
									>
										<Icon icon={Mic01Icon} size={18} /> Записать роль
									</a>
								{/if}
							</li>
						{:else}
							<li class="muted">Ролей пока нет.</li>
						{/each}
					</ul>
				</section>
				<section class="panel stack" aria-labelledby="script-heading">
					<h2 id="script-heading">Текст произведения</h2>
					{#each content.segments as segment (segment.id)}
						<details open={content.segments.length === 1}>
							<summary>{segment.title}</summary>
							<ol class="list script-list">
								{#each segment.fragments as fragment (fragment.id)}
									<li>
										<strong>{roleNames[fragment.roleId]}</strong>
										<p class="script-text">
											<ScriptLine text={fragment.text} />
										</p>
									</li>
								{/each}
							</ol>
						</details>
					{/each}
				</section>
			{:else if !data.content.isSuccess}
				<section class="panel stack">
					<h2>Текст произведения</h2>
					<Feedback errs={data.content.errs} />
				</section>
			{/if}
		</div>
	</div>
{:else if !data.work.isSuccess}
	<section class="panel stack failure">
		<h1>Не удалось открыть произведение</h1>
		<Feedback errs={data.work.errs} />
	</section>
{/if}

<style>
	.work-layout {
		display: grid;
		grid-template:
			'aside intro' auto
			'aside content' 1fr / 16rem minmax(0, 1fr);
		align-items: start;
		gap: 2.75rem;
		margin-top: 1.625rem;
	}

	.work-aside,
	.work-main {
		display: grid;
		align-content: start;
		gap: 0.75rem;
		min-width: 0;
	}

	.work-intro {
		grid-area: intro;
	}

	.work-aside {
		grid-area: aside;
	}

	.work-main {
		grid-area: content;
		gap: 1.75rem;
	}

	.author {
		margin-top: 0.625rem;
		color: var(--muted);
	}

	.work-intro h1 {
		font-size: clamp(1.875rem, 3vw, 2.5rem);
		text-wrap: wrap;
	}

	.work-data {
		display: grid;
		grid-template-columns: repeat(auto-fit, minmax(min(100%, 7.5rem), 1fr));
		gap: 0.875rem;
		padding: 1.25rem 0;
		margin: 1.75rem 0 0;
		border-block: 1px solid var(--line);
		font-variant-numeric: tabular-nums;
	}

	dt,
	.role-row .muted {
		color: var(--muted);
		font-size: 0.875rem;
	}

	dd {
		margin: 0.5rem 0 0;
	}

	.description {
		max-width: 72ch;
		margin-top: 1.25rem;
		color: #53645a;
		overflow-wrap: anywhere;
		white-space: pre-wrap;
	}

	.account-link {
		font-size: 0.9375rem;
		line-height: 1.5;
	}

	.role-list {
		gap: 0;
	}

	.role-row {
		justify-content: space-between;
		padding: 0.875rem 0;
		border-top: 1px solid var(--line);
	}

	.role-row:last-child {
		padding-bottom: 0;
	}

	.role-name {
		flex-wrap: nowrap;
		min-width: 0;
	}

	.role-icon {
		display: grid;
		flex-shrink: 0;
		place-items: center;
		width: 2.5rem;
		height: 2.5rem;
		border-radius: 0.5rem;
		background: var(--pale);
		color: var(--green);
	}

	details {
		border-top: 1px solid var(--line);
	}

	summary {
		padding: 0.875rem 0;
		font-weight: 600;
		cursor: pointer;
	}

	.script-list {
		max-height: 24rem;
		padding: 0.25rem 0.875rem 0.25rem 0;
		overflow: auto;
	}

	.script-text {
		max-width: 72ch;
		margin-top: 0.25rem;
		color: #53645a;
		overflow-wrap: anywhere;
		white-space: pre-wrap;
	}

	.failure {
		margin-top: 1.625rem;
	}

	@media (width <= 1100px) {
		.work-layout {
			grid-template-columns: 13rem minmax(0, 1fr);
			gap: 1.75rem;
		}
	}

	@media (width <= 635px) {
		.work-layout {
			grid-template-columns: minmax(0, 1fr);
			grid-template-areas: 'intro' 'aside' 'content';
			gap: 1.5rem;
		}

		.work-aside {
			max-width: 14rem;
		}
	}
</style>

<script lang="ts">
	import { page } from '$app/state';
	import { resolve } from '$app/paths';
	import { ArrowLeft01Icon, Mic01Icon, MusicNote01Icon } from '@hugeicons/core-free-icons';
	import Icon from '#lib/components/layout/Icon.svelte';
	import DateLabel from '#lib/components/_c_shared/DateLabel.svelte';
	import Feedback from '#lib/components/_c_shared/Feedback.svelte';
	import Pagination from '#lib/components/_c_shared/Pagination.svelte';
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
</script>

<svelte:head><title>{work?.title ?? 'Произведение'} — Теремок</title></svelte:head>
<div class="stack">
	<div>
		<a class="button secondary" href={resolve('/(public)/works')}>
			<Icon icon={ArrowLeft01Icon} size={18} /> Библиотека
		</a>
	</div>
	{#if work}
		<section class="panel stack work-intro">
			<div>
				<h1>{work.title}</h1>
				<span class="muted">{work.author} · <DateLabel value={work.publishedAt} /></span>
			</div>
			{#if work.description}<p>{work.description}</p>{/if}
			{#if allowed}
				<div>
					<a
						class="button"
						href={resolve('/(app)/works/[workId]/assemble', { workId: data.workId })}
					>
						<Icon icon={MusicNote01Icon} size={18} /> Собрать озвучку
					</a>
				</div>
			{:else if data.user}
				<div>
					<a class="link" href={resolve('/(app)/account')}>
						{data.user.mustChangePassword ? 'Сменить пароль' : 'Подтвердить почту'},
						чтобы записывать и собирать озвучки
					</a>
				</div>
			{:else}
				<div>
					<a
						class="link"
						href={resolve(
							`/(auth)/login?returnTo=${encodeURIComponent(page.url.pathname)}`
						)}
					>
						Войти, чтобы записывать и собирать озвучки
					</a>
				</div>
			{/if}
		</section>
		<section class="panel stack" id="renders">
			<h2>Готовые сборки</h2>
			{#if !data.renders.isSuccess}
				<Feedback errs={data.renders.errs} />
			{:else}
				{#each data.renders.data.items as render (render.id)}
					<RenderCard {render} {segmentTitles} showStatus={false} />
				{:else}
					<p class="muted">Сборок пока нет.</p>
				{/each}
				<Pagination total={data.renders.data.total} offset={data.offset} url={page.url} />
			{/if}
		</section>
		{#if content}
			<section class="panel stack">
				<h2>Роли</h2>
				<ul class="list">
					{#each content.roles as role (role.id)}
						<li class="list-item role-row row">
							<div>
								<h3>{role.name}</h3>
								<span class="muted">Реплик · {fragmentCounts[role.id] ?? 0}</span>
							</div>
							{#if allowed}<a
									class="button secondary"
									href={resolve('/(app)/studio/[workId]/[roleId]', {
										workId: data.workId,
										roleId: role.id
									})}
								>
									<Icon icon={Mic01Icon} size={18} /> Записать роль
								</a>{/if}
						</li>
					{/each}
				</ul>
			</section>
			<section class="panel stack">
				<h2>Текст произведения</h2>
				{#each content.segments as segment (segment.id)}
					<details open={content.segments.length === 1}>
						<summary>{segment.title}</summary>
						<ol class="list">
							{#each segment.fragments as fragment (fragment.id)}
								<li class="list-item">
									<strong>{roleNames[fragment.roleId]}</strong>
									<p class="script-text">{fragment.text}</p>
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
	{:else if !data.work.isSuccess}
		<section class="panel stack">
			<h1>Не удалось открыть произведение</h1>
			<Feedback errs={data.work.errs} />
		</section>
	{/if}
</div>

<style>
	.work-intro h1 {
		margin-bottom: 4px;
	}

	.role-row {
		justify-content: space-between;
	}

	summary {
		padding: 12px 0;
		font-weight: 600;
		cursor: pointer;
	}

	.script-text {
		white-space: pre-wrap;
	}
</style>

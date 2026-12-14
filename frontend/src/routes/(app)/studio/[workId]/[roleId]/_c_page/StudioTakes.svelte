<script lang="ts">
	import { resolve } from '$app/paths';
	import {
		ArrowDown01Icon,
		ArrowLeft01Icon,
		ArrowRight01Icon,
		Delete02Icon,
		Download01Icon
	} from '@hugeicons/core-free-icons';
	import { toast } from 'svelte-sonner';
	import Icon from '#lib/components/layout/Icon.svelte';
	import DateLabel from '#lib/components/_c_shared/DateLabel.svelte';
	import Feedback from '#lib/components/_c_shared/Feedback.svelte';
	import type { Take } from '#lib/ts/work/contracts.ts';
	import type { StudioPageState } from '../studio-page-state.svelte';
	import TakeName from './TakeName.svelte';

	interface Props {
		state: StudioPageState;
	}

	let { state }: Props = $props();
	const publicationBusy = $derived(state.selectionBusy);
	const formatNumber = new Intl.NumberFormat('ru-RU', { maximumFractionDigits: 2 });

	async function deleteTake(take: Take) {
		if (publicationBusy || !window.confirm('Удалить дубль «' + take.name + '»?')) return;
		if (await state.deleteTake(take)) toast.success('Дубль удалён');
	}

	function toggleDirection() {
		state.direction = state.direction === 'asc' ? 'desc' : 'asc';
		void state.loadTakes(0);
	}
</script>

<section class="panel takes" aria-labelledby="takes-heading" aria-busy={state.listBusy}>
	<div class="row take-toolbar">
		<h2 id="takes-heading">Мои дубли <span class="badge">{state.total}</span></h2>
		{#if state.total > 1}
			<div class="row">
				<label class="sr-only" for="studio-sort">Сортировка</label>
				<select
					id="studio-sort"
					bind:value={state.sort}
					disabled={state.busyTakeId !== null}
					onchange={() => state.loadTakes(0)}
				>
					<option value="date">По дате</option><option value="duration">
						По длине
					</option><option value="name">По имени</option>
				</select>
				<button
					type="button"
					class="icon-button"
					class:reversed={state.direction === 'asc'}
					aria-label={state.direction === 'asc'
						? 'По возрастанию. Сменить порядок'
						: 'По убыванию. Сменить порядок'}
					title={state.direction === 'asc' ? 'По возрастанию' : 'По убыванию'}
					disabled={state.busyTakeId !== null}
					onclick={toggleDirection}
				>
					<Icon icon={ArrowDown01Icon} size={18} />
				</button>
			</div>
		{/if}
	</div>
	{#key state.fragmentId + ':' + state.offset}
		<div class="take-scroll">
			{#if state.listErrors.length}
				<Feedback errs={state.listErrors} />
				<div>
					<button
						type="button"
						class="button secondary"
						disabled={state.listBusy}
						onclick={() => state.loadTakes()}
					>
						Обновить список
					</button>
				</div>
			{/if}
			{#if state.listBusy}<span class="muted" role="status">Обновляем список…</span>{/if}
			<ul class="list take-list">
				{#each state.takes as take (take.id)}
					<li
						class="take-item"
						class:chosen={state.picked[take.fragmentId]?.id === take.id}
					>
						<div class="take-identity">
							<div class="row take-details">
								<span class="muted">
									<DateLabel value={take.createdAt} /> · {formatNumber.format(
										take.durationMs / 1000
									)} сек. · {take.format.toUpperCase()}
								</span>
							</div>
							<TakeName
								name={take.name}
								busy={state.busyTakeId === take.id}
								locked={publicationBusy && state.busyTakeId !== take.id}
								onSave={(name) => state.renameTake(take, name)}
							/>
						</div>
						<div class="row take-controls">
							<audio
								controls
								preload="none"
								aria-label={'Прослушать ' + take.name}
								src={'/api/v1/takes/' + take.id + '/audio'}
							></audio>
							<a
								class="icon-button"
								href={resolve('/api/v1/[...path]?download=true', {
									path: 'takes/' + take.id + '/audio'
								})}
								aria-label={'Скачать ' + take.name}
								title="Скачать"
								download
							>
								<Icon icon={Download01Icon} size={18} />
							</a>
							<button
								type="button"
								class="icon-button delete-take"
								aria-label={'Удалить ' + take.name}
								title="Удалить дубль"
								disabled={publicationBusy}
								onclick={() => deleteTake(take)}
							>
								<Icon icon={Delete02Icon} size={18} />
							</button>
						</div>
						<label class="check-label">
							<input
								type="radio"
								name={'take-' + take.fragmentId}
								checked={state.picked[take.fragmentId]?.id === take.id}
								disabled={publicationBusy}
								onchange={() => state.setSelection(take, true)}
							/>
							{state.picked[take.fragmentId]?.id === take.id
								? 'Выбран для публикации'
								: 'Выбрать для публикации'}
						</label>
					</li>
				{:else}
					{#if !state.listBusy && !state.listErrors.length}<li class="muted">
							Для этой реплики пока нет дублей.
						</li>{/if}
				{/each}
			</ul>
		</div>
	{/key}
	{#if state.total > 20 || state.offset > 0}
		<nav class="pagination" aria-label="Страницы дублей">
			<button
				type="button"
				class="button secondary"
				disabled={state.offset === 0 || state.listBusy}
				onclick={() => state.loadTakes(Math.max(0, state.offset - 20))}
			>
				<Icon icon={ArrowLeft01Icon} size={16} /> Назад
			</button>
			<span class="muted">
				{state.offset + 1}–{Math.min(state.offset + 20, state.total)} из {state.total}
			</span>
			<button
				type="button"
				class="button secondary"
				disabled={state.offset + 20 >= state.total || state.listBusy}
				onclick={() => state.loadTakes(state.offset + 20)}
			>
				Далее <Icon icon={ArrowRight01Icon} size={16} />
			</button>
		</nav>
	{/if}
</section>

<style>
	.takes {
		display: flex;
		flex: 1;
		flex-direction: column;
		min-height: 0;
		padding: 0;
		overflow: hidden;
		container-type: inline-size;
	}

	.take-scroll {
		flex: 1;
		min-height: 0;
		padding: 0 1.125rem 1rem;
		overflow: auto;
		overscroll-behavior: contain;
	}

	.pagination {
		justify-content: space-between;
		padding: 0.5rem 1rem;
		border-top: 1px solid var(--line);
	}

	h2 {
		display: inline-flex;
		align-items: center;
		gap: 0.625rem;
		white-space: nowrap;
	}

	.take-toolbar .row {
		gap: 0.5rem;
	}

	.take-toolbar select,
	.take-toolbar .icon-button {
		min-height: 2.25rem;
		padding-block: 0.375rem;
		font-size: 0.9rem;
	}

	.take-toolbar .icon-button {
		width: 2.25rem;
	}

	.take-identity {
		display: grid;
		gap: 0.375rem;
		min-width: 0;
	}

	.check-label {
		width: fit-content;
		font-size: 0.9375rem;
		cursor: pointer;
	}

	.chosen .check-label {
		color: var(--green-hover);
		font-weight: 600;
	}

	.take-list {
		gap: 0.625rem;
	}

	.take-item {
		display: grid;
		grid-template-columns: minmax(0, 1fr);
		gap: 0.375rem;
		min-width: 0;
		padding: 0.75rem 0.875rem;
		border: 1px solid var(--line);
		border-radius: 0.625rem;
	}

	.take-item.chosen {
		border-color: #9abb9f;
		background: #f7faf7;
	}

	.take-controls {
		gap: 0.5rem;
	}

	.take-controls audio {
		flex: 1 1 12rem;
		min-width: min(100%, 12rem);
		max-width: 100%;
	}

	.take-details {
		gap: 8px;
		font-size: 0.875rem;
	}

	.reversed {
		transform: scaleY(-1);
	}

	.delete-take {
		color: var(--red);
	}

	.take-toolbar {
		justify-content: space-between;
		padding: 0.875rem 1.125rem;
	}

	@container (width > 42rem) {
		.take-item {
			grid-template-columns: minmax(0, 1fr) minmax(16rem, 1.2fr);
			grid-template-areas: 'name audio' 'selection audio';
			align-items: center;
			column-gap: 1.125rem;
		}

		.take-identity {
			grid-area: name;
		}

		.take-controls {
			grid-area: audio;
		}

		.check-label {
			grid-area: selection;
		}
	}

	@media (width <= 990px), (height <= 620px) {
		.takes {
			flex: none;
			min-height: 9rem;
			max-height: 70dvh;
		}
	}
</style>

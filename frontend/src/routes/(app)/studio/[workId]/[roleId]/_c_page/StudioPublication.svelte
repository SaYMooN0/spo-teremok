<script lang="ts">
	import { Cancel01Icon } from '@hugeicons/core-free-icons';
	import Icon from '#lib/components/layout/Icon.svelte';
	import Feedback from '#lib/components/_c_shared/Feedback.svelte';
	import StatusBadge from '#lib/components/_c_shared/StatusBadge.svelte';
	import type { StudioPageState } from '../studio-page-state.svelte';
	let { state }: { state: StudioPageState } = $props();
	let dialog: HTMLDialogElement;
</script>

<button
	type="button"
	class="button"
	class:secondary={state.selectedCount !== state.lines.length}
	aria-haspopup="dialog"
	disabled={state.mode !== 'idle'}
	onclick={() => dialog.showModal()}
>
	{state.isPublishing ? 'Публикуем…' : 'Публикация'}
</button>
<dialog bind:this={dialog} aria-labelledby="publication-heading">
	<div class="stack">
		<div class="row toolbar">
			<h2 id="publication-heading">Публикация роли</h2>
			<button
				type="button"
				class="icon-button"
				aria-label="Закрыть"
				onclick={() => dialog.close()}
			>
				<Icon icon={Cancel01Icon} size={17} />
			</button>
		</div>
		<div class="row toolbar">
			<strong>{state.roleName} · {state.selectedCount} из {state.lines.length}</strong>
			{#if state.operationStatus}<StatusBadge status={state.operationStatus} />{/if}
		</div>
		{#if state.operationStatus === 'Succeeded'}
			<p class="notice" role="status">Роль опубликована и доступна для сборки озвучки.</p>
		{:else if state.operationStatus === 'Pending'}
			<p role="status" class="muted">
				Готовим копии выбранных дублей. Статус обновится автоматически.
			</p>
		{:else if state.selectedCount !== state.lines.length}
			<p class="muted">Выберите по одному дублю для каждой реплики роли.</p>
		{/if}
		{#if state.selectedCount}
			<ul class="list" aria-label="Выбранные дубли">
				{#each state.lines as line, i (line.id)}
					{@const chosen = state.picked[line.id]}
					{#if chosen}
						<li>
							<span class="muted">Реплика {i + 1}</span>
							<strong>{chosen.name}</strong>
							<button
								class="icon-button"
								type="button"
								disabled={state.selectionBusy}
								aria-label={'Снять выбор для реплики ' + (i + 1)}
								title="Снять выбор"
								onclick={() => state.setSelection(chosen, false)}
							>
								<Icon icon={Cancel01Icon} size={16} />
							</button>
						</li>
					{/if}
				{/each}
			</ul>
			<label class="check-label">
				<input
					type="checkbox"
					bind:checked={state.deleteSelected}
					disabled={state.isPublishing}
				/>
				Удалить выбранные дубли после публикации
			</label>
		{/if}
		<Feedback errs={state.operationErrors} />
		<div class="row actions">
			<button type="button" class="button secondary" onclick={() => dialog.close()}>
				В студию
			</button>
			<button
				type="button"
				class="button"
				disabled={state.selectionBusy ||
					!state.selectedCount ||
					state.selectedCount !== state.lines.length}
				onclick={() => state.publish()}
			>
				{state.isPublishing ? 'Публикуем…' : 'Опубликовать роль'}
			</button>
		</div>
	</div>
</dialog>

<style>
	dialog {
		width: min(38rem, 92vw);
		max-height: 90dvh;
		padding: 1.5rem;
		overflow: auto;
		border: 1px solid var(--line);
		border-radius: 1rem;
		color: inherit;
		box-shadow: 0 1rem 4rem #17311d26;
	}

	dialog::backdrop {
		background: #14231b66;
	}

	.toolbar {
		justify-content: space-between;
	}

	.actions {
		justify-content: end;
	}

	.stack {
		overflow-wrap: anywhere;
	}

	ul {
		gap: 0;
		max-height: 38dvh;
		overflow: auto;
		border: 1px solid var(--line);
		border-radius: 0.625rem;
	}

	li {
		display: grid;
		grid-template-columns: auto minmax(0, 1fr) auto;
		align-items: center;
		gap: 1rem;
		padding: 0.5rem 0.75rem;
	}

	li + li {
		border-top: 1px solid var(--line);
	}
</style>

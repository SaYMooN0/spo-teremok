<script lang="ts">
	import { goto, invalidateAll } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { ArrowLeft01Icon } from '@hugeicons/core-free-icons';
	import {
		Add01Icon,
		ArrowDown01Icon,
		ArrowUp01Icon,
		Delete02Icon,
		Upload01Icon
	} from '@hugeicons/core-free-icons';
	import { untrack } from 'svelte';
	import { toast } from 'svelte-sonner';
	import Feedback from '#lib/components/_c_shared/Feedback.svelte';
	import Icon from '#lib/components/layout/Icon.svelte';
	import { apiRequest, jsonRequest } from '#lib/ts/backend-communication/api-client.ts';
	import type { Err } from '#lib/ts/errors/err.ts';
	import { errMessage } from '#lib/ts/errors/ru.ts';
	import type { AdminWork, WorkInput } from '#lib/ts/work/contracts.ts';

	let { work }: { work?: AdminWork } = $props();
	const initial = $derived(
		work
			? {
					title: work.title,
					author: work.author,
					description: work.description,
					roles: work.document.roles,
					segments: work.document.segments
				}
			: { title: '', author: '', description: '', roles: [], segments: [] }
	);
	const copy = (): WorkInput => JSON.parse(JSON.stringify(initial)) as WorkInput;
	let model = $state<WorkInput>(untrack(copy));
	let errs = $state<Err[]>([]);
	let busy = $state<'save' | 'publish' | 'delete' | 'import' | ''>('');
	let importDialog = $state<HTMLDialogElement>();
	let importInput = $state<HTMLInputElement>();
	let importFile = $state<File>();
	let importErrors = $state<Err[]>([]);
	const hasInput = $derived(
		!!(
			model.title ||
			model.author ||
			model.description ||
			model.roles.length ||
			model.segments.length
		)
	);
	let confirmDelete = $state(false);
	const readonly = $derived(work?.status === 'Published');
	const pending = $derived(readonly && !work?.contentReady);
	const requestPath = $derived('/api/v1/admin/works' + (work ? '/' + work.id : ''));
	const allFields = $derived(
		new Set([
			'title',
			'author',
			'description',
			'roles',
			'segments',
			...model.roles.flatMap((_, i) => [`roles[${i}].name`, `roles[${i}].key`]),
			...model.segments.flatMap((s, i) => [
				`segments[${i}].title`,
				`segments[${i}].fragments`,
				...s.fragments.flatMap((_, j) => [
					`segments[${i}].fragments[${j}].text`,
					`segments[${i}].fragments[${j}].roleKey`
				])
			])
		])
	);
	$effect(() => {
		if (pending) {
			const timer = setInterval(() => void invalidateAll(), 2500);
			return () => clearInterval(timer);
		}
	});

	function move<T>(items: T[], index: number, delta: number) {
		const next = index + delta;
		const current = items[index];
		const target = items[next];
		if (current === undefined || target === undefined) return;
		items[next] = current;
		items[index] = target;
	}

	function addRole() {
		model.roles.push({ key: 'role-' + crypto.randomUUID(), name: '' });
	}
	function addSegment() {
		model.segments.push({ key: 'segment-' + crypto.randomUUID(), title: '', fragments: [] });
	}

	async function importWork() {
		if (work || busy || !importFile) return;
		busy = 'import';
		importErrors = [];
		try {
			const result = await apiRequest<{ work: AdminWork; changed: boolean }>(
				fetch,
				'/api/v1/admin/works/import',
				{
					method: 'POST',
					headers: { 'content-type': 'application/json' },
					body: importFile
				}
			);
			if (!result.isSuccess) {
				importErrors = result.errs;
				return;
			}
			importDialog?.close();
			toast.success(
				result.data.changed ? 'Черновик импортирован' : 'Открыт существующий черновик'
			);
			await goto(resolve('/(admin)/admin/works/[workId]', { workId: result.data.work.id }), {
				invalidateAll: true
			});
		} finally {
			busy = '';
		}
	}

	async function save(event: SubmitEvent) {
		event.preventDefault();
		if (busy || readonly) return;
		const publish = (event.submitter as HTMLButtonElement | null)?.value === 'publish';
		busy = publish ? 'publish' : 'save';
		errs = [];
		try {
			const saved = await apiRequest<AdminWork>(
				fetch,
				requestPath,
				jsonRequest(work ? 'PUT' : 'POST', model)
			);
			if (!saved.isSuccess) {
				errs = saved.errs;
				return;
			}
			if (publish && work) {
				const result = await apiRequest<AdminWork>(
					fetch,
					requestPath + '/publish',
					jsonRequest('POST')
				);
				if (!result.isSuccess) {
					errs = result.errs;
					return;
				}
				toast.success('Произведение опубликовано');
			} else {
				toast.success('Черновик сохранён');
			}
			if (!work)
				await goto(resolve('/(admin)/admin/works/[workId]', { workId: saved.data.id }), {
					invalidateAll: true
				});
			else await invalidateAll();
		} finally {
			busy = '';
		}
	}

	async function remove() {
		if (!work || busy || readonly) return;
		busy = 'delete';
		errs = [];
		try {
			const result = await apiRequest<void>(fetch, requestPath, jsonRequest('DELETE'));
			if (result.isSuccess) {
				toast.success('Черновик удалён');
				await goto(resolve('/(admin)/admin/works'), { invalidateAll: true });
			} else errs = result.errs;
		} finally {
			busy = '';
		}
	}
</script>

<a class="back" href={resolve('/(admin)/admin/works')}>
	<Icon icon={ArrowLeft01Icon} size={17} /> К произведениям
</a>
<div class="page-heading">
	<h1>{work?.title ?? 'Новое произведение'}</h1>
	{#if work}
		<span class="badge" class:positive={readonly && !pending}>
			{pending ? 'Готовится к показу' : readonly ? 'Опубликовано' : 'Черновик'}
		</span>
	{:else}
		<button
			type="button"
			class="button secondary"
			disabled={!!busy}
			onclick={() => importDialog?.showModal()}
		>
			<Icon icon={Upload01Icon} size={18} /> Импортировать JSON
		</button>
		<dialog
			bind:this={importDialog}
			aria-labelledby="import-heading"
			oncancel={(event) => {
				if (busy) event.preventDefault();
			}}
			onclose={() => {
				if (importInput) importInput.value = '';
				importFile = undefined;
				importErrors = [];
			}}
		>
			<div class="stack">
				<h2 id="import-heading">Импорт произведения</h2>
				<p class="muted">
					Выберите JSON с ролями, сегментами и репликами. Если черновик с таким же ключом <code>
						importKey
					</code> уже есть, импорт заменит его содержимое.
				</p>
				{#if hasInput}
					<p class="notice">
						После импорта введённые на этой странице данные будут потеряны.
					</p>
				{/if}
				<div class="field">
					<label for="work-import">Файл JSON</label>
					<input
						type="file"
						id="work-import"
						bind:this={importInput}
						accept=".json,application/json"
						disabled={!!busy}
						onchange={(event) => {
							importFile = event.currentTarget.files?.[0];
							importErrors = [];
						}}
					/>
				</div>
				{#if importErrors.length}
					<ul class="error-list" role="alert">
						{#each importErrors as err, index (index)}
							<li>
								{#if err.field}<code>{err.field}</code> —
								{/if}{err.code === 'request.invalid_json'
									? 'Проверьте синтаксис и структуру JSON.'
									: errMessage(err)}
							</li>
						{/each}
					</ul>
				{/if}
				<div class="actions editor-actions">
					<button
						class="button secondary"
						type="button"
						disabled={!!busy}
						onclick={() => importDialog?.close()}
					>
						Отмена
					</button>
					<button
						class="button"
						type="button"
						disabled={!importFile || !!busy}
						onclick={importWork}
					>
						{busy === 'import' ? 'Импортируем…' : 'Импортировать черновик'}
					</button>
				</div>
			</div>
		</dialog>
	{/if}
</div>
{#if pending}
	<p class="notice publication-note" role="status">Текст готовится к показу в библиотеке.</p>
{:else if readonly && work}
	<p class="publication-note">
		<a class="link" href={resolve('/(public)/works/[workId]', { workId: work.id })}>
			Открыть в библиотеке
		</a>
	</p>
{/if}

<form class="stack work-editor" onsubmit={save} aria-busy={!!busy}>
	<section class="panel stack">
		<h2>О произведении</h2>
		<div class="metadata">
			<div class="field">
				<label for="work-title">Название</label>
				<input
					id="work-title"
					required
					maxlength="200"
					bind:value={model.title}
					{readonly}
				/>
				<Feedback {errs} field="title" />
			</div>
			<div class="field">
				<label for="work-author">Автор</label>
				<input
					id="work-author"
					required
					maxlength="200"
					bind:value={model.author}
					{readonly}
				/>
				<Feedback {errs} field="author" />
			</div>
			<div class="field description">
				<label for="work-description">Описание</label>
				<textarea
					id="work-description"
					maxlength="4000"
					rows="4"
					bind:value={model.description}
					{readonly}></textarea>
				<Feedback {errs} field="description" />
			</div>
		</div>
	</section>
	<section class="panel stack">
		<h2>Роли</h2>
		{#if model.roles.length === 0}<p class="muted">Ролей пока нет.</p>{/if}
		{#each model.roles as role, i (role.key)}
			<div class="row">
				<div class="field editor-field">
					<label for={'role-' + role.key}>Название роли {i + 1}</label>
					<input
						id={'role-' + role.key}
						required
						maxlength="160"
						bind:value={role.name}
						{readonly}
					/>
					<Feedback {errs} field={`roles[${i}].name`} />
					<Feedback {errs} field={`roles[${i}].key`} />
				</div>
				{#if !readonly}
					<button
						type="button"
						class="icon-button"
						title="Удалить роль"
						aria-label={'Удалить роль ' + (role.name || i + 1)}
						disabled={!!busy ||
							model.segments.some((s) =>
								s.fragments.some((f) => f.roleKey === role.key)
							)}
						onclick={() => model.roles.splice(i, 1)}
					>
						<Icon icon={Delete02Icon} size={18} />
					</button>
				{/if}
			</div>
		{/each}
		<Feedback {errs} field="roles" />
		{#if !readonly}
			<div>
				<button class="button secondary" type="button" onclick={addRole} disabled={!!busy}>
					<Icon icon={Add01Icon} size={18} /> Добавить роль
				</button>
			</div>
		{/if}
	</section>
	<section class="panel stack">
		<h2>Сегменты и реплики</h2>
		{#if !readonly}
			<p class="muted">
				Ремарки пишите в квадратных скобках, например «[тихо] Кто здесь?». При расчёте
				длительности записи они не учитываются.
			</p>
		{/if}
		{#if model.segments.length === 0}<p class="muted">Сегментов пока нет.</p>{/if}
		{#each model.segments as segment, i (segment.key)}
			<fieldset class="stack segment">
				<legend>Сегмент {i + 1}</legend>
				<div class="row editor-row">
					<div class="field editor-field">
						<label for={'segment-' + segment.key}>Название сегмента</label>
						<input
							id={'segment-' + segment.key}
							required
							maxlength="200"
							bind:value={segment.title}
							{readonly}
						/>
						<Feedback {errs} field={`segments[${i}].title`} />
					</div>
					{#if !readonly}
						<div class="row">
							<button
								type="button"
								class="icon-button"
								title="Поднять сегмент"
								aria-label={'Поднять сегмент ' + (i + 1)}
								disabled={!!busy || i === 0}
								onclick={() => move(model.segments, i, -1)}
							>
								<Icon icon={ArrowUp01Icon} size={18} />
							</button>
							<button
								type="button"
								class="icon-button"
								title="Опустить сегмент"
								aria-label={'Опустить сегмент ' + (i + 1)}
								disabled={!!busy || i === model.segments.length - 1}
								onclick={() => move(model.segments, i, 1)}
							>
								<Icon icon={ArrowDown01Icon} size={18} />
							</button>
							<button
								type="button"
								class="icon-button"
								title="Удалить сегмент"
								aria-label={'Удалить сегмент ' + (i + 1)}
								disabled={!!busy}
								onclick={() => model.segments.splice(i, 1)}
							>
								<Icon icon={Delete02Icon} size={18} />
							</button>
						</div>
					{/if}
				</div>
				{#each segment.fragments as fragment, j (fragment.key)}
					<div class="stack fragment">
						<div class="row editor-row">
							<div class="field editor-field">
								<label for={'fragment-role-' + fragment.key}>
									Роль в реплике {j + 1}
								</label>
								<select
									id={'fragment-role-' + fragment.key}
									bind:value={fragment.roleKey}
									required
									disabled={readonly}
								>
									{#each model.roles as role (role.key)}<option value={role.key}>
											{role.name || 'Роль без названия'}
										</option>{/each}
								</select>
								<Feedback {errs} field={`segments[${i}].fragments[${j}].roleKey`} />
							</div>
							{#if !readonly}
								<div class="row">
									<button
										type="button"
										class="icon-button"
										title="Поднять реплику"
										aria-label={'Поднять реплику ' + (j + 1)}
										disabled={!!busy || j === 0}
										onclick={() => move(segment.fragments, j, -1)}
									>
										<Icon icon={ArrowUp01Icon} size={18} />
									</button>
									<button
										type="button"
										class="icon-button"
										title="Опустить реплику"
										aria-label={'Опустить реплику ' + (j + 1)}
										disabled={!!busy || j === segment.fragments.length - 1}
										onclick={() => move(segment.fragments, j, 1)}
									>
										<Icon icon={ArrowDown01Icon} size={18} />
									</button>
									<button
										type="button"
										class="icon-button"
										title="Удалить реплику"
										aria-label={'Удалить реплику ' + (j + 1)}
										disabled={!!busy}
										onclick={() => segment.fragments.splice(j, 1)}
									>
										<Icon icon={Delete02Icon} size={18} />
									</button>
								</div>
							{/if}
						</div>
						<div class="field">
							<label for={'fragment-text-' + fragment.key}>
								Текст реплики {j + 1}
							</label>
							<textarea
								id={'fragment-text-' + fragment.key}
								rows="3"
								bind:value={fragment.text}
								required
								{readonly}></textarea>
							<Feedback {errs} field={`segments[${i}].fragments[${j}].text`} />
						</div>
					</div>
				{/each}
				<Feedback {errs} field={`segments[${i}].fragments`} />
				{#if !readonly}
					<div>
						<button
							class="button secondary"
							type="button"
							disabled={!!busy || !model.roles.length}
							onclick={() =>
								segment.fragments.push({
									key: 'line-' + crypto.randomUUID(),
									roleKey: model.roles[0]?.key ?? '',
									text: ''
								})}
						>
							<Icon icon={Add01Icon} size={18} /> Добавить реплику
						</button>
					</div>
				{/if}
			</fieldset>
		{/each}
		<Feedback {errs} field="segments" />
		{#if !readonly}
			<div>
				<button
					class="button secondary"
					type="button"
					onclick={addSegment}
					disabled={!!busy}
				>
					<Icon icon={Add01Icon} size={18} /> Добавить сегмент
				</button>
			</div>
		{/if}
	</section>
	<Feedback errs={errs.filter((err) => !err.field || !allFields.has(err.field))} />
	{#if !readonly}
		<div class="panel actions editor-actions">
			<button class="button" type="submit" value="save" disabled={!!busy}>
				{busy === 'save' ? 'Сохраняем…' : 'Сохранить черновик'}
			</button>
			{#if work}
				<button class="button secondary" type="submit" value="publish" disabled={!!busy}>
					{busy === 'publish' ? 'Публикуем…' : 'Сохранить и опубликовать'}
				</button>
				<button
					class="button danger"
					type="button"
					disabled={!!busy}
					onclick={() => {
						confirmDelete = true;
					}}
				>
					Удалить
				</button>
			{/if}
		</div>
		{#if confirmDelete}
			<div class="notice stack">
				<span>Удалить черновик произведения?</span>
				<div class="actions">
					<button class="button danger" type="button" disabled={!!busy} onclick={remove}>
						Удалить черновик
					</button>
					<button
						class="button secondary"
						type="button"
						disabled={!!busy}
						onclick={() => {
							confirmDelete = false;
						}}
					>
						Отмена
					</button>
				</div>
			</div>
		{/if}
	{/if}
</form>

<style>
	dialog {
		width: min(36rem, 94vw);
		padding: 1.5rem;
		border: 1px solid var(--line);
		border-radius: 0.875rem;
		color: inherit;
		box-shadow: 0 1rem 4rem #17311d26;
	}

	dialog::backdrop {
		background: #14231b66;
	}

	dialog .stack {
		grid-template-columns: minmax(0, 1fr);
		overflow-wrap: anywhere;
	}

	input::file-selector-button {
		padding: 0.5rem 0.75rem;
		margin-right: 0.75rem;
		border: 0;
		border-radius: 0.5rem;
		background: var(--pale);
		color: var(--green-hover);
		font: inherit;
		cursor: pointer;
	}

	.page-heading {
		margin-top: 1.625rem;
	}

	.publication-note {
		margin-bottom: 1.125rem;
	}

	.work-editor {
		gap: 1.5rem;
	}

	.metadata {
		display: grid;
		grid-template-columns: repeat(2, minmax(0, 1fr));
		gap: 1.125rem;
	}

	.description {
		grid-column: 1 / -1;
	}

	.editor-actions {
		justify-content: end;
	}

	.editor-field {
		flex: 1;
		min-width: 12rem;
	}

	.editor-row {
		align-items: end;
	}

	.segment {
		min-inline-size: 0;
		padding: 1rem;
		margin: 0;
		border: 1px solid var(--line);
		border-radius: 0.75rem;
	}

	.segment legend {
		padding: 0 0.25rem;
		font-weight: 600;
	}

	.fragment {
		padding: 0.75rem 0;
		border-top: 1px solid var(--line);
	}

	@media (width <= 600px) {
		.metadata {
			grid-template-columns: minmax(0, 1fr);
		}

		.editor-actions {
			justify-content: start;
		}
	}
</style>

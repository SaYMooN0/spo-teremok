<script lang="ts">
	import { goto, invalidateAll } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { toast } from 'svelte-sonner';
	import PasswordInput from '#lib/components/_c_shared/PasswordInput.svelte';
	import Feedback from '#lib/components/_c_shared/Feedback.svelte';
	import { apiRequest, jsonRequest } from '#lib/ts/backend-communication/api-client.ts';
	import type { Err } from '#lib/ts/errors/err.ts';
	import type { PageProps } from './$types';

	let { data }: PageProps = $props();
	let currentPassword = $state('');
	let newPassword = $state('');
	let repeat = $state('');
	let busy = $state('');
	let errors = $state<{ area: string; items: Err[] }>({ area: '', items: [] });
	const profileFields = new Set(['displayName']);
	const passwordFields = new Set(['currentPassword', 'newPassword', 'repeat']);
	const areaErrors = (area: string) => (errors.area === area ? errors.items : []);

	async function send(area: string, path: string, method: string, body?: unknown) {
		if (busy) return null;
		busy = area;
		errors = { area, items: [] };
		try {
			const result = await apiRequest(
				fetch,
				'/api/v1/auth/' + path,
				jsonRequest(method, body)
			);
			if (!result.isSuccess) errors = { area, items: result.errs };
			return result;
		} finally {
			busy = '';
		}
	}

	async function profile(event: SubmitEvent) {
		event.preventDefault();
		const fields = new FormData(event.currentTarget as HTMLFormElement);
		const result = await send('profile', 'profile', 'PATCH', {
			displayName: fields.get('displayName')
		});
		if (result?.isSuccess) {
			await invalidateAll();
			toast.success('Имя сохранено');
		}
	}

	async function change(event: SubmitEvent) {
		event.preventDefault();
		if (newPassword !== repeat) {
			errors = {
				area: 'password',
				items: [{ code: 'auth.password_mismatch', field: 'repeat' }]
			};
			return;
		}
		const result = await send('password', 'change-password', 'POST', {
			currentPassword,
			newPassword
		});
		if (result?.isSuccess) {
			currentPassword = newPassword = repeat = '';
			if (result.data === undefined)
				await goto(resolve('/(auth)/login'), { invalidateAll: true });
			else await invalidateAll();
			toast.success('Пароль изменён');
		}
	}

	async function resend() {
		const result = await send('confirmation', 'resend-confirmation', 'POST', {
			email: data.user?.email
		});
		if (result?.isSuccess)
			toast.success('Если требуется подтверждение, мы отправим новое письмо');
	}
</script>

<svelte:head><title>Аккаунт — Теремок</title></svelte:head>
<div class="page-heading">
	<h1>Аккаунт</h1>
</div>
{#if data.user}
	<div class="stack narrow">
		{#if data.user.mustChangePassword}
			<div class="notice">Задайте новый пароль, чтобы продолжить работу.</div>
		{:else}
			<section class="panel stack">
				<div class="profile-header">
					<span class="profile-avatar" aria-hidden="true">
						{Array.from(data.user.displayName.trim())[0]?.toLocaleUpperCase('ru') ??
							'Т'}
					</span>
					<div class="profile-identity">
						<h2>{data.user.displayName}</h2>
						<p class="muted">{data.user.email}</p>
					</div>
				</div>
				<div class="row profile-status">
					<span class="badge" class:positive={data.user.emailConfirmed}>
						{data.user.emailConfirmed ? 'Почта подтверждена' : 'Почта не подтверждена'}
					</span>
					{#if data.user.isAdmin}<span class="badge">Администратор</span>{/if}
				</div>
				{#if !data.user.emailConfirmed}
					<p>
						Подтвердите почту, чтобы записывать дубли, публиковать роли и заказывать
						сборки.
					</p>
					<button
						class="button secondary"
						type="button"
						disabled={!!busy}
						onclick={resend}
					>
						{busy === 'confirmation' ? 'Отправляем…' : 'Отправить письмо ещё раз'}
					</button>
					<Feedback errs={areaErrors('confirmation')} />
				{/if}
				<form class="stack" method="post" onsubmit={profile}>
					<div class="field">
						<label for="account-name">Публичное имя</label><input
							id="account-name"
							name="displayName"
							value={data.user.displayName}
							autocomplete="nickname"
							required
							minlength="2"
							maxlength="60"
						/><Feedback errs={areaErrors('profile')} field="displayName" />
					</div>
					<Feedback
						errs={areaErrors('profile').filter(
							(err) => !err.field || !profileFields.has(err.field)
						)}
					/>
					<div>
						<button class="button" disabled={!!busy}>
							{busy === 'profile' ? 'Сохраняем…' : 'Сохранить имя'}
						</button>
					</div>
				</form>
			</section>
		{/if}
		<form class="panel stack" method="post" onsubmit={change}>
			<h2>Смена пароля</h2>
			<div class="field">
				<label for="current-password">Текущий пароль</label><PasswordInput
					id="current-password"
					autocomplete="current-password"
					required
					bind:value={currentPassword}
				/><Feedback errs={areaErrors('password')} field="currentPassword" />
			</div>
			<div class="field">
				<label for="new-password">Новый пароль</label><PasswordInput
					id="new-password"
					autocomplete="new-password"
					required
					minlength={12}
					maxlength={128}
					bind:value={newPassword}
				/><Feedback errs={areaErrors('password')} field="newPassword" />
			</div>
			<div class="field">
				<label for="repeat-password">Повторите новый пароль</label><PasswordInput
					id="repeat-password"
					autocomplete="new-password"
					required
					maxlength={128}
					bind:value={repeat}
				/><Feedback errs={areaErrors('password')} field="repeat" />
			</div>
			<Feedback
				errs={areaErrors('password').filter(
					(err) => !err.field || !passwordFields.has(err.field)
				)}
			/>
			<div>
				<button class="button" disabled={!!busy}>
					{busy === 'password' ? 'Меняем…' : 'Изменить пароль'}
				</button>
			</div>
		</form>
	</div>
{/if}

<style>
	.profile-header {
		display: flex;
		align-items: center;
		gap: 1.125rem;
	}

	.profile-avatar {
		display: grid;
		flex-shrink: 0;
		place-items: center;
		width: 3.875rem;
		height: 3.875rem;
		border-radius: 50%;
		background: #e3ede5;
		color: #356a44;
		font-size: 1.5rem;
		font-weight: 600;
	}

	.profile-identity {
		min-width: 0;
		overflow-wrap: anywhere;
	}

	.profile-identity p {
		margin-top: 0.25rem;
	}

	.profile-status {
		padding-bottom: 1.125rem;
		border-bottom: 1px solid var(--line);
	}
</style>

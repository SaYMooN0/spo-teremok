<script lang="ts">
	import { goto, invalidateAll } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { page } from '$app/state';
	import { BookOpen01Icon } from '@hugeicons/core-free-icons';
	import { tick } from 'svelte';
	import Icon from '#lib/components/layout/Icon.svelte';
	import PasswordInput from '#lib/components/_c_shared/PasswordInput.svelte';
	import Feedback from '#lib/components/_c_shared/Feedback.svelte';
	import { apiRequest, jsonRequest } from '#lib/ts/backend-communication/api-client.ts';
	import type { Err } from '#lib/ts/errors/err.ts';

	type Mode = 'login' | 'register' | 'forgot-password' | 'reset-password' | 'confirm-email';
	interface Props {
		mode: Mode;
	}
	let { mode }: Props = $props();
	const titles: Record<Mode, string> = {
		login: 'С возвращением',
		register: 'Создать аккаунт',
		'forgot-password': 'Восстановление пароля',
		'reset-password': 'Новый пароль',
		'confirm-email': 'Подтверждение почты'
	};
	const descriptions: Record<Mode, string> = {
		login: 'Войдите, чтобы записать роль или продолжить с сохранённых дублей.',
		register: 'После регистрации мы отправим письмо для подтверждения адреса.',
		'forgot-password': 'Укажите адрес почты, на который зарегистрирован аккаунт.',
		'reset-password': 'Задайте новый пароль для своего аккаунта.',
		'confirm-email': 'Подтвердите адрес из письма, чтобы записывать и собирать озвучки.'
	};
	let email = $state('');
	let displayName = $state('');
	let password = $state('');
	let repeat = $state('');
	let errs = $state<Err[]>([]);
	let busy = $state(false);
	let done = $state(false);
	const token = $derived(page.url.searchParams.get('token') ?? '');
	const newPassword = $derived(mode === 'register' || mode === 'reset-password');
	const passwordField = $derived(mode === 'reset-password' ? 'newPassword' : 'password');
	const fields = new Set(['email', 'displayName', 'password', 'newPassword', 'repeat']);

	const hasError = (field: string) => errs.some((err) => err.field === field);

	async function focusError(form: HTMLFormElement) {
		await tick();
		form.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus();
	}

	async function submit(event: SubmitEvent) {
		event.preventDefault();
		if (busy) return;
		const form = event.currentTarget as HTMLFormElement;
		errs = [];
		if (newPassword && password !== repeat) {
			errs = [{ code: 'auth.password_mismatch', field: 'repeat' }];
			await focusError(form);
			return;
		}
		const bodies = {
			login: { email, password },
			register: { email, password, displayName },
			'forgot-password': { email },
			'reset-password': { token, newPassword: password },
			'confirm-email': { token }
		};
		busy = true;
		try {
			const result = await apiRequest<{
				mustChangePassword: boolean;
				emailConfirmed: boolean;
			}>(fetch, '/api/v1/auth/' + mode, jsonRequest('POST', bodies[mode]));
			if (!result.isSuccess) {
				errs = result.errs;
				await focusError(form);
				return;
			}
			password = '';
			repeat = '';
			if (mode === 'login') {
				const requested = page.url.searchParams.get('returnTo');
				const target = requested ? URL.parse(requested, page.url.href) : null;
				if (result.data.mustChangePassword || !result.data.emailConfirmed) {
					await goto(resolve('/(app)/account'), { invalidateAll: true });
				} else if (
					target?.origin === page.url.origin &&
					target.pathname.startsWith('/') &&
					!target.pathname.startsWith('//')
				) {
					// The return URL already includes the base path and has been checked against the current origin.
					// eslint-disable-next-line svelte/no-navigation-without-resolve
					await goto(target, { invalidateAll: true });
				} else {
					await goto(resolve('/(public)/works'), { invalidateAll: true });
				}
			} else {
				if (mode === 'confirm-email' || mode === 'reset-password') await invalidateAll();
				done = true;
			}
		} finally {
			busy = false;
		}
	}
</script>

<svelte:head>
	<title>{titles[mode]} — Теремок</title><meta name="referrer" content="no-referrer" />
</svelte:head>

<section class="auth-panel stack" aria-labelledby="auth-heading">
	<span class="auth-mark"><Icon icon={BookOpen01Icon} size={25} /></span>
	<h1 id="auth-heading">{titles[mode]}</h1>
	{#if !done}<p class="muted">{descriptions[mode]}</p>{/if}
	{#if done}
		<div class="notice" role="status">
			{#if mode === 'register'}Проверьте почту. Мы отправили письмо со ссылкой для
				подтверждения.
			{:else if mode === 'forgot-password'}Если аккаунт с таким адресом существует, мы
				отправим письмо со ссылкой для восстановления.
			{:else if mode === 'confirm-email'}Адрес почты подтверждён.
			{:else}Пароль изменён. Войдите с новым паролем.{/if}
		</div>
		<a
			class="button secondary"
			href={mode === 'confirm-email' && page.data.user
				? resolve('/(app)/account')
				: resolve('/(auth)/login')}
		>
			{mode === 'confirm-email' && page.data.user ? 'В аккаунт' : 'Ко входу'}
		</a>
	{:else if (mode === 'confirm-email' || mode === 'reset-password') && !token}
		<p role="alert">Откройте ссылку из письма целиком.</p>
		<a
			class="link"
			href={mode === 'reset-password'
				? resolve('/(auth)/forgot-password')
				: resolve('/(app)/account')}
		>
			{mode === 'reset-password' ? 'Запросить новое письмо' : 'В аккаунт'}
		</a>
	{:else}
		<form class="stack" method="post" onsubmit={submit}>
			{#if mode === 'register'}
				<div class="field">
					<label for="display-name">Публичное имя</label><input
						id="display-name"
						name="displayName"
						autocomplete="nickname"
						minlength="2"
						maxlength="60"
						required
						bind:value={displayName}
						aria-invalid={hasError('displayName')}
						aria-describedby={hasError('displayName')
							? 'display-name-error'
							: undefined}
					/><Feedback {errs} field="displayName" id="display-name-error" />
				</div>
			{/if}
			{#if mode === 'login' || mode === 'register' || mode === 'forgot-password'}
				<div class="field">
					<label for="email">Электронная почта</label><input
						id="email"
						name="email"
						type="email"
						autocomplete="email"
						maxlength="254"
						required
						bind:value={email}
						aria-invalid={hasError('email')}
						aria-describedby={hasError('email') ? 'email-error' : undefined}
					/><Feedback {errs} field="email" id="email-error" />
				</div>
			{/if}
			{#if mode === 'login' || newPassword}
				<div class="field">
					<label for="password">
						{mode === 'reset-password' ? 'Новый пароль' : 'Пароль'}
					</label>
					<PasswordInput
						id="password"
						name={passwordField}
						autocomplete={newPassword ? 'new-password' : 'current-password'}
						minlength={newPassword ? 12 : undefined}
						maxlength={128}
						required
						bind:value={password}
						aria-invalid={hasError(passwordField)}
						aria-describedby={hasError(passwordField)
							? 'password-error'
							: newPassword
								? 'password-hint'
								: undefined}
					/>
					{#if newPassword}<span class="muted hint" id="password-hint">
							От 12 до 128 символов
						</span>{/if}
					<Feedback {errs} field={passwordField} id="password-error" />
				</div>
			{/if}
			{#if newPassword}
				<div class="field">
					<label for="repeat">Повторите пароль</label><PasswordInput
						id="repeat"
						autocomplete="new-password"
						maxlength={128}
						required
						bind:value={repeat}
						aria-invalid={hasError('repeat')}
						aria-describedby={hasError('repeat') ? 'repeat-error' : undefined}
					/><Feedback {errs} field="repeat" id="repeat-error" />
				</div>
			{/if}
			<Feedback errs={errs.filter((err) => !err.field || !fields.has(err.field))} />
			<button class="button" disabled={busy}>
				{busy
					? 'Подождите…'
					: mode === 'login'
						? 'Войти'
						: mode === 'register'
							? 'Зарегистрироваться'
							: mode === 'confirm-email'
								? 'Подтвердить почту'
								: mode === 'reset-password'
									? 'Сохранить пароль'
									: 'Отправить ссылку'}
			</button>
		</form>
		{#if mode === 'login'}
			<div class="auth-links">
				<a class="link" href={resolve('/(auth)/register')}>Создать аккаунт</a><a
					class="link"
					href={resolve('/(auth)/forgot-password')}
				>
					Забыли пароль?
				</a>
			</div>
		{:else if mode !== 'confirm-email'}
			<a class="link" href={resolve('/(auth)/login')}>Вернуться ко входу</a>
		{/if}
	{/if}
</section>

<style>
	.auth-panel {
		width: 100%;
		max-width: 25.375rem;
	}

	.auth-panel h1 {
		font-size: 1.875rem;
	}

	.auth-mark {
		display: grid;
		place-items: center;
		width: 3.625rem;
		height: 3.625rem;
		margin-bottom: 0.5rem;
		border-radius: 0.875rem;
		background: var(--pale);
		color: var(--green);
	}

	form {
		margin-top: 0.75rem;
	}

	.auth-links {
		display: flex;
		flex-wrap: wrap;
		justify-content: space-between;
		gap: 0.75rem;
		margin-top: 0.5rem;
		font-size: 0.875rem;
	}

	.hint {
		font-size: 0.875rem;
	}
</style>

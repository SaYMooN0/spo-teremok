<script lang="ts">
	import { goto, invalidateAll } from '$app/navigation';
	import { resolve } from '$app/paths';
	import { page } from '$app/state';
	import Feedback from '#lib/components/_c_shared/Feedback.svelte';
	import { apiRequest, jsonRequest } from '#lib/ts/backend-communication/api-client.ts';
	import type { Err } from '#lib/ts/errors/err.ts';

	type Mode = 'login' | 'register' | 'forgot-password' | 'reset-password' | 'confirm-email';
	let { mode }: { mode: Mode } = $props();
	const titles: Record<Mode, string> = {
		login: 'Вход',
		register: 'Регистрация',
		'forgot-password': 'Восстановление пароля',
		'reset-password': 'Новый пароль',
		'confirm-email': 'Подтверждение почты'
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

	async function submit(event: SubmitEvent) {
		event.preventDefault();
		if (busy) return;
		errs = [];
		if (newPassword && password !== repeat) {
			errs = [{ code: 'auth.password_mismatch', field: 'repeat' }];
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

<section class="panel narrow auth-panel stack">
	<h1>{titles[mode]}</h1>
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
					/><Feedback {errs} field="displayName" />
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
					/><Feedback {errs} field="email" />
				</div>
			{/if}
			{#if mode === 'login' || newPassword}
				<div class="field">
					<label for="password">
						{mode === 'reset-password' ? 'Новый пароль' : 'Пароль'}
					</label>
					<input
						id="password"
						name={passwordField}
						type="password"
						autocomplete={newPassword ? 'new-password' : 'current-password'}
						minlength={newPassword ? 12 : undefined}
						maxlength="128"
						required
						bind:value={password}
					/>
					{#if newPassword}<span class="muted">От 12 до 128 символов</span>{/if}
					<Feedback {errs} field={passwordField} />
				</div>
			{/if}
			{#if newPassword}
				<div class="field">
					<label for="repeat">Повторите пароль</label><input
						id="repeat"
						type="password"
						autocomplete="new-password"
						maxlength="128"
						required
						bind:value={repeat}
					/><Feedback {errs} field="repeat" />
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
			<div class="actions">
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

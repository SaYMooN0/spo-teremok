<script lang="ts">
	import Brand from '#lib/components/layout/Brand.svelte';
	import type { LayoutProps } from './$types';

	let { children }: LayoutProps = $props();
</script>

<div class="auth-page">
	<div class="auth-about">
		<Brand />
		<div class="about-content">
			<p class="about-title">У каждой истории<br />может быть<br /><em>ваш голос.</em></p>
			<p class="about-description">
				Выбирайте произведение, записывайте реплики и собирайте истории из голосов разных
				людей.
			</p>
			<div class="about-books" aria-hidden="true">
				<div class="mini-book first">Теремок</div>
				<div class="mini-book second">Красная<br />Шапочка</div>
				<div class="mini-book third">Колобок</div>
			</div>
		</div>
	</div>
	<main class="auth-main" id="main" tabindex="-1">
		{@render children()}
	</main>
</div>

<style>
	.auth-page {
		display: grid;
		grid-template-columns: repeat(2, minmax(0, 1fr));
		min-height: 100vh;
		background: white;
	}

	.auth-about {
		display: flex;
		flex-direction: column;
		padding: 2.75rem clamp(1.5rem, 4vw, 3.75rem);
		overflow: hidden;
		background: #eaf0e9;
		color: #315f3e;
	}

	.about-content {
		padding: 2.75rem 0;
		margin: auto 0;
	}

	.about-title {
		font-size: clamp(2.5rem, 4.15vw, 4.125rem);
		font-weight: 500;
		line-height: 1.15;
		letter-spacing: -0.035em;
	}

	.about-title em {
		font-family: Georgia, serif;
		font-weight: 400;
		white-space: nowrap;
	}

	.about-description {
		max-width: 40ch;
		margin-top: 1.5rem;
		color: #516a56;
		font-size: 0.9375rem;
	}

	.about-books {
		display: flex;
		align-items: center;
		gap: clamp(0.625rem, 1vw, 1.125rem);
		padding-left: 0.625rem;
		margin-top: 3.25rem;
	}

	.mini-book {
		display: grid;
		place-items: center;
		width: clamp(4rem, 8vw, 8rem);
		aspect-ratio: 11 / 15;
		padding: 0.625rem;
		border-left: 5px solid #ffffff15;
		border-radius: 2px 5px 5px 2px;
		font-family: Georgia, serif;
		font-size: clamp(0.75rem, 1.25vw, 1.25rem);
		text-align: center;
		box-shadow: 5px 8px 15px #3a533b18;
	}

	.first {
		background: #315e49;
		color: #ede4c6;
		transform: rotate(-7deg);
	}

	.second {
		aspect-ratio: 11 / 16;
		background: #963e35;
		color: #f5e4cc;
		transform: rotate(4deg);
	}

	.third {
		background: #d8bb7c;
		color: #6b4e29;
		transform: rotate(-4deg);
	}

	.auth-main {
		display: grid;
		place-items: center;
		min-width: 0;
		padding: 2.75rem clamp(1.25rem, 5vw, 3rem);
	}

	@media (width <= 650px) {
		.auth-page {
			grid-template-columns: minmax(0, 1fr);
			grid-template-rows: auto 1fr;
		}

		.auth-about {
			padding: 1.125rem 1.5rem;
		}

		.about-content {
			display: none;
		}

		.auth-main {
			align-items: start;
			padding-top: 2rem;
		}
	}
</style>

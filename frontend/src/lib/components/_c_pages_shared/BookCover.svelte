<script lang="ts">
	import { BookOpen01Icon } from '@hugeicons/core-free-icons';
	import Icon from '../layout/Icon.svelte';

	interface Props {
		title: string;
		author?: string;
		large?: boolean;
	}

	let { title, author = '', large = false }: Props = $props();
	const palettes = [
		['#355846', '#e5d8ad'],
		['#8d4439', '#f7e9d6'],
		['#d2bd8e', '#493c24'],
		['#536a7a', '#e4e8db'],
		['#705b6f', '#e9d9d0'],
		['#686b48', '#e8dfb9']
	];
	const hash = $derived([...title].reduce((sum, character) => sum + character.charCodeAt(0), 0));
	const palette = $derived(palettes[hash % palettes.length]);
	const titleSize = $derived(
		title.length > 35 ? '1.25rem' : title.length > 22 ? '1.375rem' : '1.625rem'
	);
</script>

<div
	class="book-cover"
	class:large
	class:long={title.length > 16}
	style:--cover={palette[0]}
	style:--ink={palette[1]}
	style:--title-size={titleSize}
	aria-hidden="true"
>
	<div class="cover-frame">
		<span class="cover-author">{author}</span>
		<div class="cover-title">{title}</div>
		<div class="cover-emblem">
			<Icon icon={BookOpen01Icon} size={large ? 43 : 30} strokeWidth={1} />
		</div>
		<span class="cover-caption">Теремок</span>
	</div>
	<div class="book-spine"></div>
</div>

<style>
	.book-cover {
		position: relative;
		display: flex;
		aspect-ratio: 3 / 4;
		padding: 0.875rem 0.75rem 0.875rem 1.25rem;
		overflow: hidden;
		border-radius: 3px 7px 7px 3px;
		background: var(--cover);
		color: var(--ink);
		box-shadow: 1px 3px 6px #293c2d12;
		container-type: inline-size;
	}

	.book-spine {
		position: absolute;
		inset: 0 auto 0 0;
		width: 0.5rem;
		border-right: 1px solid #00000018;
		background: #00000012;
	}

	.cover-frame {
		position: relative;
		display: grid;
		grid-template-rows: minmax(1rem, 1fr) minmax(0, 3fr) auto auto;
		align-items: center;
		gap: clamp(0.25rem, 5cqi, 0.625rem);
		width: 100%;
		padding: clamp(0.5rem, 10cqi, 1.125rem) 0.625rem 0.875rem;
		border: 1px solid color-mix(in srgb, var(--ink) 30%, transparent);
	}

	.cover-author,
	.cover-caption {
		overflow: hidden;
		font-size: clamp(0.4375rem, 5cqi, 0.6875rem);
		line-height: 1.4;
		text-align: center;
		text-overflow: ellipsis;
		white-space: nowrap;
	}

	.cover-title {
		display: -webkit-box;
		max-height: 100%;
		overflow: hidden;
		font-family: Georgia, 'Times New Roman', serif;
		font-size: clamp(0.75rem, 14cqi, var(--title-size));
		line-height: 1.2;
		text-align: center;
		text-wrap: balance;
		hyphens: manual;
		overflow-wrap: anywhere;
		-webkit-box-orient: vertical;
		-webkit-line-clamp: 3;
		line-clamp: 3;
	}

	.cover-emblem {
		display: flex;
		justify-content: center;
		opacity: 0.8;
	}

	.cover-caption {
		font-size: clamp(0.375rem, 4cqi, 0.5625rem);
	}

	.large {
		padding: 1.375rem 1rem 1.375rem 1.625rem;
	}

	.large .cover-title {
		font-size: clamp(1rem, 17cqi, 2.125rem);
	}

	.long .cover-title {
		font-size: clamp(0.75rem, 11cqi, var(--title-size));
	}

	.large .cover-author {
		font-size: 0.8125rem;
	}

	@container (width < 120px) {
		.cover-frame {
			grid-template-rows: auto minmax(0, 1fr) auto;
			padding-inline: 0.3125rem;
		}

		.cover-caption {
			display: none;
		}
	}
</style>

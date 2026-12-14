<script lang="ts">
	let {
		vertical = false,
		value = $bindable(),
		initial,
		min,
		max,
		label
	}: {
		vertical?: boolean;
		value: number;
		initial: number;
		min: number;
		max: number;
		label: string;
	} = $props();

	function resize(event: PointerEvent & { currentTarget: HTMLButtonElement }) {
		const handle = event.currentTarget;
		if (!handle.hasPointerCapture(event.pointerId)) return;
		const bounds = handle.parentElement!.getBoundingClientRect();
		const fraction = vertical
			? (bounds.right - event.clientX) / bounds.width
			: (event.clientY - bounds.top) / bounds.height;
		value = Math.min(max, Math.max(min, fraction * 100));
	}

	function adjust(event: KeyboardEvent) {
		const increase = vertical ? 'ArrowLeft' : 'ArrowDown';
		const decrease = vertical ? 'ArrowRight' : 'ArrowUp';
		if (event.key !== increase && event.key !== decrease) return;
		event.preventDefault();
		value = Math.min(max, Math.max(min, value + (event.key === increase ? 3 : -3)));
	}
</script>

<button
	class:vertical
	type="button"
	aria-label={label + ', ' + Math.round(value) + '%'}
	title={label + '. Двойной щелчок — сбросить размер'}
	onpointerdown={(event) => {
		if (event.button === 0) event.currentTarget.setPointerCapture(event.pointerId);
	}}
	onpointermove={resize}
	onkeydown={adjust}
	onclick={(event) => {
		if (event.detail === 0 || event.detail === 2) value = initial;
	}}
></button>

<style>
	button {
		display: grid;
		flex: none;
		place-items: center;
		height: 16px;
		padding: 0;
		cursor: row-resize;
		touch-action: none;
		user-select: none;
	}

	button::before {
		width: 3rem;
		height: 4px;
		border-radius: 4px;
		background: #c4ceca;
		content: '';
	}

	button.vertical {
		width: 16px;
		height: 100%;
		cursor: col-resize;
	}

	.vertical::before {
		width: 4px;
		height: 3rem;
	}

	button:hover::before,
	button:active::before,
	button:focus-visible::before {
		background: var(--green);
	}

	button:focus-visible {
		outline-offset: -3px;
	}

	@media (width <= 990px), (height <= 620px) {
		button {
			display: none;
		}
	}
</style>

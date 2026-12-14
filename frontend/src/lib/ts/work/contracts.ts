import type { AudioFormat } from '../media/recording-duration';

export type Page<T> = { items: T[]; total: number };
export type PublicWork = {
	id: string;
	title: string;
	author: string;
	description: string;
	publishedAt: string;
};
export type AdminSummary = Omit<PublicWork, 'publishedAt'> & {
	importKey: string | null;
	status: 'Draft' | 'Published';
	contentReady: boolean;
	publishedAt: string | null;
	createdAt: string;
	updatedAt: string;
};
export type RoleInput = { key: string; name: string };
export type FragmentInput = { key: string; roleKey: string; text: string };
export type SegmentInput = { key: string; title: string; fragments: FragmentInput[] };
export type WorkInput = {
	title: string;
	author: string;
	description: string;
	roles: RoleInput[];
	segments: SegmentInput[];
};
export type AdminWork = AdminSummary & { document: Pick<WorkInput, 'roles' | 'segments'> };
export type Fragment = { id: string; roleId: string; text: string; wordCount: number };
export type Content = {
	workId: string;
	title: string;
	roles: { id: string; name: string }[];
	segments: { id: string; title: string; fragments: Fragment[] }[];
};
export type SelectedTake = Pick<Take, 'id' | 'fragmentId' | 'name'>;
export type TakePage = Page<Take> & {
	nextNumber: number;
	recordedFragments: string[];
	selections: SelectedTake[];
};
export type Take = {
	id: string;
	fragmentId: string;
	name: string;
	createdAt: string;
	durationMs: number;
	format: AudioFormat;
};
export type AcceptedOperation = { id: string; statusUrl: string };
export type PublicationOperation = {
	id: string;
	status: 'Pending' | 'Succeeded' | 'Failed';
	errorCode?: string;
};
export type RolePublication = {
	id: string;
	workId: string;
	roleId: string;
	displayName: string;
	createdAt: string;
};
export type RenderOutput = {
	index: number;
	segmentId: string | null;
	format: AudioFormat;
	durationMs: number;
	url: string;
};
export type Render = {
	id: string;
	workId: string;
	displayName: string;
	status: 'Queued' | 'Running' | 'Succeeded' | 'Failed';
	format: AudioFormat;
	splitBySegment: boolean;
	errorCode: string | null;
	createdAt: string;
	completedAt: string | null;
	outputs: RenderOutput[];
};
export type Statistics = {
	users: number | null;
	publishedWorks: number | null;
	takes: number | null;
	publishedRoles: number | null;
	renders: number | null;
	queued: number | null;
	running: number | null;
	failed: number | null;
	partial: boolean;
};

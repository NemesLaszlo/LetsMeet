import type { RequestHandler } from 'msw';
import { http, HttpResponse } from 'msw/http';
import type {
  PhotoDto,
  PhotosDeleteData,
  PhotosDeleteResponses,
  PhotosSetMainData,
  PhotosSetMainResponses,
} from '../../api/generated';
import { answer, refuse } from '../../mocks/answers';
import { portrait } from '../../mocks/portrait';
import type { World } from '../../mocks/world';

const mostPhotos = 12;

export function photoMocks(world: World): RequestHandler[] {
  const own = () => world.members.find(({ id }) => id === world.user!.id)!;
  const gone = () => refuse(404, 'PhotoNotFound', 'This photo is no longer here.');

  /** The main photo first, then the newest. */
  function setMain(owner: ReturnType<typeof own>, id: string | null): void {
    owner.mainPhotoId = id;
    owner.photos = owner.photos
      .map((photo) => ({ ...photo, isMain: photo.id === id }))
      .sort(
        (one, other) =>
          Number(other.isMain) - Number(one.isMain) || other.createdAt.localeCompare(one.createdAt),
      );
  }

  return [
    // By hand, because this request is a form with a file.
    http.post('*/api/photos', async ({ request }) => {
      const member = own();
      if (member.photos.length >= mostPhotos) {
        return refuse(409, 'TooManyPhotos', `You can have ${mostPhotos} photos.`);
      }
      // A browser test cannot read the file of a request, and then there are no numbers either.
      const sent = await request.formData().catch(() => new FormData());
      const size = Number(sent.get('cropSize') ?? 640);
      if (size < 200) return refuse(400, 'PhotoCropInvalid', 'The part is too small.');
      const photo: PhotoDto = {
        id: `new-photo-${member.photos.length + 1}`,
        isMain: false,
        width: size,
        height: size,
        createdAt: new Date().toISOString(),
      };
      member.photos.push(photo);
      setMain(member, member.mainPhotoId ?? photo.id);
      return HttpResponse.json(photo, { status: 201 });
    }),
    answer<PhotosSetMainData, PhotosSetMainResponses>(
      'put',
      '/api/photos/{id}/main',
      ({ path }) => {
        if (!own().photos.some(({ id }) => id === path.id)) return gone();
        setMain(own(), path.id);
      },
    ),
    answer<PhotosDeleteData, PhotosDeleteResponses>('delete', '/api/photos/{id}', ({ path }) => {
      const owner = world.members.find(({ photos }) => photos.some(({ id }) => id === path.id));
      const isAllowed = owner === own() || world.user!.permissions.includes('Moderator');
      if (!owner || !isAllowed) return gone();
      owner.photos = owner.photos.filter(({ id }) => id !== path.id);
      const [newest] = owner.photos;
      setMain(owner, owner.mainPhotoId === path.id ? (newest?.id ?? null) : owner.mainPhotoId);
    }),
    http.get('*/api/photos/:id/:size', ({ params }) => {
      return new HttpResponse(portrait(String(params.id)), {
        headers: { 'Content-Type': 'image/svg+xml' },
      });
    }),
  ];
}

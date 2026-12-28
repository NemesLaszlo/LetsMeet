import type { RequestHandler } from 'msw';
import { http, HttpResponse } from 'msw/http';
import type { Credentials, FirstAdministrator, SignInMethods } from '../../api/account';
import type { AppGetInfoData, AppGetInfoResponses } from '../../api/generated';
import { answer, refuse } from '../../mocks/answers';
import type { World } from '../../mocks/handlers';
import { people, type Person } from '../../mocks/people';
import { holding } from '../../mocks/permissions';

/** The public part of the server. Every name of a demo person signs in, and the password "wrong" is refused. */
export function accountMocks(world: World): RequestHandler[] {
  const methods: SignInMethods = {
    local: true,
    directory: false,
    windows: false,
    providers: [],
    registrationOpen: true,
    passwordResetByMail: true,
    setupOpen: false,
    ...world.scenario.methods,
  };

  const signIn = async (request: Request) => {
    const { userName, password } = (await request.json()) as Credentials;
    const found = people.find((one) => one.userName === userName.toLowerCase());
    // 400 and not 401, which only means that the session has ended.
    if (!found || password === 'wrong') {
      return refuse(400, 'WrongPassword', 'The user name or the password is not right');
    }
    world.user = found;
    return signedIn(found);
  };

  return [
    answer<AppGetInfoData, AppGetInfoResponses>('get', '/api/app', () => ({
      name: 'LetsMeet',
      logo: null,
      version: '1.0.0',
      demo: false,
      mail: true,
      comments: { transports: ['WebSockets', 'ServerSentEvents', 'LongPolling'] },
      photos: { maxUploadBytes: 10 * 1024 * 1024, maxPhotos: 12 },
      ...world.scenario.app,
      links: { privacy: null, terms: null, contact: null, ...world.scenario.app?.links },
    })),
    http.get('*/api/account/methods', () => HttpResponse.json(methods)),
    http.get('*/api/account/me', () => {
      if (!world.user) return refuse(401, 'LoginRequired', 'Please sign in.');
      return signedIn(world.user);
    }),
    http.post('*/api/account/login', ({ request }) => signIn(request)),
    http.post('*/api/account/login/directory', ({ request }) => signIn(request)),
    http.post('*/api/account/logout', () => {
      world.user = null;
      return new HttpResponse(null, { status: 204 });
    }),
    http.post('*/api/account/setup', async ({ request }) => {
      const { userName, email } = (await request.json()) as FirstAdministrator;
      if (!methods.setupOpen) return refuse(403, 'Forbidden', 'The setup is closed');
      if (userName === 'taken') {
        return refuse(409, 'UserNameTaken', 'This user name is taken');
      }
      methods.setupOpen = false;
      world.user = {
        id: '0198f000-0000-7000-8000-0000000000ff',
        userName,
        displayName: userName,
        email,
        emailConfirmed: false,
        permissions: holding('SuperAdmin'),
        mainPhotoId: null,
      };
      return signedIn(world.user);
    }),
  ];
}

/** The photo belongs to the member, and the account knows nothing of it. */
function signedIn({ mainPhotoId: _, ...user }: Person) {
  return HttpResponse.json(user);
}

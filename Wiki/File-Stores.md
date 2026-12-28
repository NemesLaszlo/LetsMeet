# File stores

Photos of the members and the logo are files. LetsMeet never puts them into the database. It keeps them in a file store, which is a folder as shipped,
and can be a store in the cloud.

- [Which one to take](#which-one-to-take)
- [A folder or a network share](#a-folder-or-a-network-share)
- [A store in the cloud](#a-store-in-the-cloud)
- [Check that it works](#check-that-it-works)
- [What to save](#what-to-save)
- [Move to another store](#move-to-another-store)
- [In detail](#in-detail)

## Which one to take

| `FileStorage:Type` | Take it when |
|---|---|
| `Physical` (default) | LetsMeet runs on one server, or on several that share a folder |
| `AmazonS3` | you use Amazon Web Services |
| `AzureBlob` | you use Microsoft Azure |
| `Minio` | you run MinIO yourself, or another store that speaks the protocol of S3 |
| `GoogleCloudStorage` | you use Google Cloud |
| `Box` | your company keeps its files in Box |
| `SharePoint` | your company keeps its files in SharePoint Online |

If you do not know, stay with the folder. With several servers and no shared folder, S3, Azure Blob Storage, MinIO and Google Cloud Storage are made
for this. Box and SharePoint are made for people who work with documents.

All settings begin with `FileStorage:` and apply after a restart. LetsMeet reads only the block of the chosen type.

## A folder or a network share

| Setting | Default | Description |
|---|---|---|
| `FileStorage:Type` | `Physical` | |
| `FileStorage:Physical:RootPath` | `FileStorage` | The folder. A relative path starts at the folder of LetsMeet. In a container, the default is `data/FileStorage` |

```
FileStorage__Physical__RootPath=/mnt/letsmeet
```

A network share works too, for example `\\server\share\letsmeet` on Windows. The account that runs LetsMeet needs the right to read, write and delete
there. In a container, the folder has to be a volume. Otherwise the files are gone with the container.

## A store in the cloud

Every value marked "secret" is better given as an environment variable or through the secret store of your platform. `RootPath` is always optional. It
is a folder in the store, such as `letsmeet/files`, and empty means the top.

### Amazon S3

Create a bucket, and a user who may read, write, list and delete in it.

| Setting | Required | Where to find it |
|---|---|---|
| `FileStorage:AmazonS3:AccessKey` | yes | AWS console > IAM > Users > the user > Security credentials > Create access key |
| `FileStorage:AmazonS3:SecretKey` | yes, secret | On the last page after "Create access key". It is shown only once |
| `FileStorage:AmazonS3:BucketName` | yes | AWS console > S3. The bucket has to exist |
| `FileStorage:AmazonS3:BucketRegion` | yes | In the same list, for example `eu-central-1` |
| `FileStorage:AmazonS3:RootPath` | no | |

```
FileStorage__Type=AmazonS3
FileStorage__AmazonS3__AccessKey=...
FileStorage__AmazonS3__SecretKey=...
FileStorage__AmazonS3__BucketName=letsmeet
FileStorage__AmazonS3__BucketRegion=eu-central-1
```

Keep the bucket private. Browsers never go there, because LetsMeet reads the file and passes it on.

### Azure Blob Storage

| Setting | Required | Where to find it |
|---|---|---|
| `FileStorage:AzureBlob:AccountName` | yes | Azure portal > the storage account > Security + networking > Access keys |
| `FileStorage:AzureBlob:AccountKey` | yes, secret | On the same page: Show keys, then Key under key1 |
| `FileStorage:AzureBlob:ContainerName` | yes | Azure portal > the storage account > Data storage > Containers. It is created if it does not exist |
| `FileStorage:AzureBlob:Url` | no | Only when the address is not `https://<AccountName>.blob.core.windows.net` |
| `FileStorage:AzureBlob:RootPath` | no | |

### MinIO and others with the protocol of S3

| Setting | Required | Description |
|---|---|---|
| `FileStorage:Minio:HostAndPort` | yes | Host and port without `https://`, for example `minio.example.com:9000`. Not those of the console |
| `FileStorage:Minio:UseSSL` | no | `true` by default. `false` only for a server in the same private network |
| `FileStorage:Minio:AccessKey` | yes | The name of a user, or an access key |
| `FileStorage:Minio:SecretKey` | yes, secret | The password of the user, or the secret key |
| `FileStorage:Minio:BucketName` | yes | It is created if it does not exist |
| `FileStorage:Minio:RootPath` | no | |

### Google Cloud Storage

Give a service account the role "Storage Object Admin" on the bucket.

| Setting | Required | Description |
|---|---|---|
| `FileStorage:GoogleCloudStorage:BucketName` | yes | The bucket has to exist |
| `FileStorage:GoogleCloudStorage:ClientEmail` | no | `client_email` in the key file of the service account. Empty: the login that the computer has at Google Cloud |
| `FileStorage:GoogleCloudStorage:PrivateKey` | with `ClientEmail`, secret | `private_key` in the same file, with its `\n` |
| `FileStorage:GoogleCloudStorage:ProjectId` | no | `project_id` in the same file |
| `FileStorage:GoogleCloudStorage:RootPath` | no | |

The key file comes from Google Cloud console > IAM & Admin > Service Accounts > the account > Keys > Add key > Create new key > JSON.

### Box

You need a "Platform App" with server authentication (JWT), and an administrator of your company at Box has to authorize it. Box Developer Console >
the app > Configuration > Generate a Public/Private Keypair downloads a file with all values.

| Setting | Required | In that file |
|---|---|---|
| `FileStorage:Box:ClientId` | yes | `boxAppSettings.clientID` |
| `FileStorage:Box:ClientSecret` | yes, secret | `boxAppSettings.clientSecret` |
| `FileStorage:Box:EnterpriseId` | yes | `enterpriseID` |
| `FileStorage:Box:PublicKeyId` | yes | `boxAppSettings.appAuth.publicKeyID` |
| `FileStorage:Box:PrivateKey` | yes, secret | `boxAppSettings.appAuth.privateKey`, with its `\n` |
| `FileStorage:Box:Passphrase` | yes, secret | `boxAppSettings.appAuth.passphrase` |
| `FileStorage:Box:RootFolderId` | no | Not in the file. The number at the end of the address when the folder is open in Box. The service account of the app needs access to the folder. `0` by default, the top folder of that account |

### SharePoint Online

You need an app registration in the Microsoft Entra admin center with the application permission `Sites.ReadWrite.All` of Microsoft Graph, and the
consent of an administrator. This permission is for all sites of the company, so ask your administrator before you choose this store.

| Setting | Required | Where to find it |
|---|---|---|
| `FileStorage:SharePoint:SiteUrl` | yes | The address of the site, for example `https://example.sharepoint.com/sites/letsmeet` |
| `FileStorage:SharePoint:DocumentLibraryName` | yes | The name of the library as the site shows it, for example `Documents` |
| `FileStorage:SharePoint:TenantId` | yes | App registrations > the app > Overview > Directory (tenant) ID |
| `FileStorage:SharePoint:ClientId` | yes | On the same page: Application (client) ID |
| `FileStorage:SharePoint:ClientSecret` | yes, secret | Certificates & secrets > New client secret, the column "Value". It ends on the day you choose there |
| `FileStorage:SharePoint:RootPath` | no | |

## Check that it works

1. The page Administration > Status says whether the file store answers.
2. Add a photo on your page and load the page again.
3. Look into the store. There is a folder `photos` with a folder for you in it, named by an id.

When a required value is missing, the start stops and names it. When the store refuses LetsMeet later, the reason is in the log.

## What to save

A backup needs the files as well as the [database](Databases.md#what-to-save). For a folder, copy it with everything in it. Stores in the cloud have
functions of their own for this, such as versions of a bucket.

Copy the database first and then the files. A photo that was added in between is then an extra file that does no harm. The other way around, the
database would name a file that is missing.

## Move to another store

The files do not move when you change the type.

1. Stop LetsMeet.
2. Copy all files to the new place with the same folders and names. Each provider has a tool for this.
3. Change the settings and start LetsMeet.
4. Look at a few photos before you delete the old ones.

## In detail

### Who gets a file

Browsers never get an address of the store. They ask LetsMeet, which looks at who is asking, reads the file and passes it on. A photo of a disabled
account is not given to anybody. The logo is the one file that visitors get without signing in.

### When the store is away

Photos do not load, and nobody can add one. Everything else works, and `/health/ready` still answers 200. When somebody deletes a photo in this time,
it is gone from the pages at once. The files are deleted as soon as the store is back, by a job that runs every hour.

### Folders

| Path | What |
|---|---|
| `photos/<member id>/<photo id>/full.webp` | the photo, at most 640 pixels wide |
| `photos/<member id>/<photo id>/thumb.webp` | the small one, 128 pixels wide |

A stored file never changes. Do not rename or delete files by hand.

### Several servers

Every server must reach the same store, see [Several servers](Several-Servers.md).

# Photos

Members can put photos on their page, and one of them stands next to their name everywhere. This page explains what happens to a picture on its way,
and why nobody can find out from it where you live.

- [Add a photo](#add-a-photo)
- [The way of a photo](#the-way-of-a-photo)
- [Who sees it](#who-sees-it)
- [Settings](#settings)
- [Check that it works](#check-that-it-works)
- [What usually goes wrong](#what-usually-goes-wrong)
- [In detail](#in-detail)

## Add a photo

Open your own page, then the tab "Photos". Pick a file or drop it there, move the square to the part you want to show, and save. The first photo
becomes your main photo, the one next to your name. You can choose another one later.

When you delete the main photo, the newest of the others takes its place. Without a photo, people see your initials on gray.

## The way of a photo

![The server checks the file, makes two new pictures from it and keeps only those](diagrams/photo-upload.png)

The file from your phone is never stored. The server reads it, cuts out the square, and paints two new pictures from it, a large one and a small one.
A phone writes more into a file than you see: the place where you were, the time, the kind of phone. None of this gets into the new pictures.

This also protects against files that only pretend to be a picture. What the server cannot read as a picture is refused, and what it can read is
painted anew.

## Who sees it

Everybody who is signed in. Without signing in, nobody gets a photo, also not with its exact address. When an account is disabled, its photos are no
longer shown to anybody.

The person deletes their own photos. Moderators can delete any photo, for example after a [report](Moderation.md).

## Settings

| Setting | Type | Default | Description |
|---|---|---|---|
| `PhotoSettings:MaxPhotosPerMember` | number | `12` | How many photos one person can have, 1 to 50. Administrators can change it on the settings page, and it then applies within seconds |
| `PhotoSettings:MaxUploadSize` | size | `10mb` | The largest file that is accepted. Applies after a restart |

```
PhotoSettings__MaxPhotosPerMember=20
PhotoSettings__MaxUploadSize=15mb
```

When you raise the size, raise the limit of the proxy too, see [Proxies and sticky sessions](Proxies-and-Sticky-Sessions.md#what-the-proxy-has-to-do).
Where the files are stored is on [File stores](File-Stores.md).

A lower number of photos deletes nothing. Whoever has more keeps them and cannot add another one.

## Check that it works

1. Take a photo with a phone that saves the place, and add it.
2. Open it, save it to your computer, and look at its properties. There must be no place in it.
3. Copy the address of the picture and open it in a private window. You must not see the photo.

## What usually goes wrong

| What you see | Why |
|---|---|
| The file is too large | It is larger than `MaxUploadSize`. If it is smaller, the proxy has a limit of its own |
| It is not a picture | LetsMeet takes JPEG, PNG and WebP. Photos of an iPhone can be HEIC, which has to be converted first. The ending of the name does not matter, only the content |
| It has too many pixels | The page makes a large picture smaller by itself. Another program that sends a picture has to do it first: the limit is 16 million, for example 4000 by 4000 |
| The server is busy | Many people are adding photos at this moment. Try again |

## In detail

### What the server checks

| # | Check | Answer when it fails |
|---|---|---|
| 1 | The file is not larger than `MaxUploadSize`, and the person has room for another photo | 413 `PhotoTooLarge`, 409 `TooManyPhotos` |
| 2 | It is a JPEG, PNG or WebP by its content, with one picture in it | 400 `PhotoNotAPicture` |
| 3 | It has at most 16 million pixels. This is read from the beginning of the file, before anything is unpacked | 400 `PhotoTooManyPixels` |
| 4 | The square lies in the picture and is at least 200 pixels wide. Without a square, the largest one in the middle is taken | 400 `PhotoCropInvalid` |

A small file can unpack to a very large picture. So a server unpacks two at a time at most. Six more wait up to 5 seconds; after that, and for a ninth one, the answer is
429 `ServerBusy`.

### What is stored

| Name | Size | Where it is shown |
|---|---|---|
| `full` | 640 by 640 pixels, or smaller when the square was smaller | on the page of the member |
| `thumb` | 128 by 128 pixels | next to the name |

Both are WebP with the quality 80. A photo that was taken sideways is turned upright first.

The database knows whose photo it is, its size and its date. The picture itself is in the file store only.

### How it is sent

The address is `GET /api/photos/{id}/{size}`, with `thumb` or `full`. LetsMeet checks who is asking, each time. The browser may keep a copy, but asks
whether it may still show it (`Cache-Control: private, no-cache` with an `ETag`). So a deleted photo is gone at the next look, and one that has not
changed is not sent again.

### Deleting

The photo disappears from the database first and is not shown any more from that moment. Then the files are deleted. If the server stops in between,
or the file store is away, a job deletes them later. It runs every hour.

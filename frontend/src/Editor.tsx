import { useEffect, useState, type FormEvent } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";
import { ArrowLeft, ImagePlus, Sparkles, Trash2 } from "lucide-react";
import { api, isDemo } from "./api";
import type { AuctionImage, AuctionInput } from "./types";
import { ErrorBox, LoadState, message, PageHeading, useAccount, useLoad } from "./shared";

const localDate = (time: number | string) => {
  const date = new Date(time);
  return new Date(date.getTime() - date.getTimezoneOffset() * 60000).toISOString().slice(0, 16);
};
const emptyInput = (): AuctionInput => ({
  name: "",
  description: "",
  startingPrice: 1000,
  bidIncrement: 500,
  startsAt: localDate(Date.now() + 3600000),
  endsAt: localDate(Date.now() + 86400000 * 7),
  tags: [],
});

export function Editor() {
  const { id } = useParams();
  const [createdId, setCreatedId] = useState<string>();
  const editingId = id || createdId;
  const result = useLoad(() => (id ? api.auction(id) : Promise.resolve(null)), [id]);
  const [input, setInput] = useState<AuctionInput>(emptyInput);
  const [tags, setTags] = useState("");
  const [images, setImages] = useState<AuctionImage[]>([]);
  const [files, setFiles] = useState<File[]>([]);
  const [previewUrls, setPreviewUrls] = useState<string[]>([]);
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const [aiBusy, setAiBusy] = useState(false);
  const [uploadComplete, setUploadComplete] = useState(false);
  const { user, notify } = useAccount();
  const navigate = useNavigate();
  useEffect(() => {
    setCreatedId(undefined);
    setFiles([]);
    setError("");
    setUploadComplete(false);
    if (!id) {
      setInput(emptyInput());
      setTags("");
      setImages([]);
    }
  }, [id]);
  useEffect(() => {
    if (result.data) {
      const auction = result.data;
      setInput({
        name: auction.name,
        description: auction.description,
        startingPrice: auction.startingPrice,
        bidIncrement: auction.bidIncrement,
        startsAt: localDate(auction.startsAt),
        endsAt: localDate(auction.endsAt),
        tags: auction.tags,
      });
      setTags(auction.tags.join(", "));
      setImages(auction.images);
    }
  }, [result.data]);
  useEffect(() => {
    const urls = files.map((file) => URL.createObjectURL(file));
    setPreviewUrls(urls);
    return () => urls.forEach((url) => URL.revokeObjectURL(url));
  }, [files]);
  const set = <K extends keyof AuctionInput>(key: K, value: AuctionInput[K]) =>
    setInput((previous) => ({ ...previous, [key]: value }));
  async function suggest() {
    setError("");
    setAiBusy(true);
    try {
      const suggestion = await api.suggest(files);
      setInput((previous) => ({
        ...previous,
        name: previous.name || suggestion.name,
        description: previous.description || suggestion.description,
      }));
      notify(
        isDemo
          ? "Demo suggestion added. Review the text before publishing."
          : "Suggestion added to empty fields. Please review it.",
      );
    } catch (error) {
      setError(message(error));
    } finally {
      setAiBusy(false);
    }
  }
  async function removeImage(imageId: string) {
    if (!editingId) return;
    setBusy(true);
    setError("");
    try {
      await api.removeImage(editingId, imageId);
      setImages(images.filter((image) => image.id !== imageId));
    } catch (error) {
      setError(message(error));
    } finally {
      setBusy(false);
    }
  }
  async function save(event: FormEvent) {
    event.preventDefault();
    setError("");
    if (Date.parse(input.startsAt) <= Date.now()) {
      setError(
        "Choose a start time in the future so your images can be uploaded before bidding starts.",
      );
      return;
    }
    if (Date.parse(input.endsAt) <= Date.parse(input.startsAt)) {
      setError("The end time must be after the start time.");
      return;
    }
    if (!input.name.trim() || !input.description.trim()) {
      setError("Add a name and a description.");
      return;
    }
    setBusy(true);
    try {
      const data = {
        ...input,
        name: input.name.trim(),
        description: input.description.trim(),
        tags: [
          ...new Set(
            tags
              .split(",")
              .map((tag) => tag.trim())
              .filter(Boolean),
          ),
        ],
        startsAt: new Date(input.startsAt).toISOString(),
        endsAt: new Date(input.endsAt).toISOString(),
      };
      const auction = editingId ? await api.update(editingId, data) : await api.create(data);
      setCreatedId(auction.id);
      setUploadComplete(false);
      for (let index = 0; index < files.length; index++) {
        try {
          const image = await api.upload(auction.id, files[index]);
          setImages((previous) => [...previous, image]);
        } catch (error) {
          setFiles(files.slice(index));
          throw new Error(
            `Auction saved, but an image could not be uploaded: ${message(error)} You can retry saving; the auction will not be duplicated.`,
          );
        }
      }
      setFiles([]);
      setUploadComplete(true);
      notify(
        id
          ? "Your auction has been updated."
          : "Your auction is published. Bidding will open at the scheduled time.",
      );
      navigate(`/auctions/${auction.id}`);
    } catch (error) {
      setError(message(error));
    } finally {
      setBusy(false);
    }
  }
  const forbidden =
    result.data && (result.data.sellerId !== user?.id || result.data.status !== "upcoming");
  return (
    <div className="page-content editor-page">
      <Link to="/my-auctions" className="back-link">
        <ArrowLeft size={16} /> My auctions
      </Link>
      <PageHeading
        eyebrow="MAKE ROOM FOR SOMETHING NEW"
        title={id ? "Edit your auction" : "Give a good thing a new home."}
      >
        <p className="muted">
          A few honest details, a good photo, and a starting price. That's all it takes.
        </p>
      </PageHeading>
      <LoadState {...result} retry={result.reload}>
        {forbidden ? (
          <ErrorBox error="Only your own upcoming auctions can be edited." />
        ) : (
          <form className="editor-layout" onSubmit={save}>
            <div className="editor-fields">
              <section className="panel">
                <div className="section-heading">
                  <h2>01 &nbsp; The story</h2>
                  <button
                    className="button secondary compact"
                    type="button"
                    disabled={
                      aiBusy || busy || !files.length || Boolean(input.name && input.description)
                    }
                    onClick={suggest}
                  >
                    <Sparkles size={16} />
                    {aiBusy ? "Thinking..." : isDemo ? "Demo suggestion" : "Suggest with AI"}
                  </button>
                </div>
                <p className="muted small">
                  Add a new photograph to enable suggestions. They fill empty fields only. Always
                  check the details.
                </p>
                <label>
                  Item name
                  <input
                    required
                    maxLength={150}
                    value={input.name}
                    onChange={(event) => set("name", event.target.value)}
                    placeholder="e.g. Oak reading chair, 1960s"
                  />
                </label>
                <label>
                  Description
                  <textarea
                    required
                    maxLength={10000}
                    rows={7}
                    value={input.description}
                    onChange={(event) => set("description", event.target.value)}
                    placeholder="Tell its story. Include the condition, dimensions, and anything a buyer should know."
                  />
                </label>
                <label>
                  Tags
                  <input
                    value={tags}
                    onChange={(event) => setTags(event.target.value)}
                    placeholder="Furniture, vintage, oak"
                  />
                  <span className="field-help">
                    Separate tags with commas. Categories are tags, too.
                  </span>
                </label>
              </section>
              <section className="panel">
                <h2>02 &nbsp; The photographs</h2>
                <p className="muted small">
                  PNG images only, up to 5 MB each. Add a few angles and show any imperfections.
                  Deleting an already uploaded photo takes effect immediately.
                </p>
                <div className="upload-area">
                  <ImagePlus size={27} />
                  <label className="upload-label" htmlFor="photos">
                    Choose photographs
                  </label>
                  <input
                    id="photos"
                    type="file"
                    accept="image/png"
                    multiple
                    disabled={busy}
                    onChange={(event) => {
                      const selected = Array.from(event.target.files || []);
                      if (
                        selected.some(
                          (file) => file.type !== "image/png" || file.size > 5 * 1024 * 1024,
                        )
                      ) {
                        setError("Every photo must be a PNG no larger than 5 MB.");
                        event.target.value = "";
                        return;
                      }
                      setError("");
                      setFiles((previous) => [...previous, ...selected]);
                      event.target.value = "";
                    }}
                  />
                </div>
                <div className="editor-images">
                  {images.map((image) => (
                    <div key={image.id}>
                      <img src={image.url} alt="Uploaded item" />
                      <button
                        type="button"
                        className="icon-button"
                        disabled={busy}
                        aria-label="Delete uploaded photo"
                        onClick={() => removeImage(image.id)}
                      >
                        <Trash2 size={16} />
                      </button>
                    </div>
                  ))}
                  {files.map((file, index) => (
                    <div key={`${file.name}-${index}`}>
                      <img src={previewUrls[index]} alt={file.name} />
                      <button
                        type="button"
                        className="icon-button"
                        disabled={busy}
                        aria-label={`Remove ${file.name}`}
                        onClick={() => setFiles(files.filter((_, position) => position !== index))}
                      >
                        <Trash2 size={16} />
                      </button>
                    </div>
                  ))}
                </div>
              </section>
            </div>
            <aside className="editor-sidebar">
              <section className="panel">
                <h2>03 &nbsp; The auction</h2>
                <label>
                  Starting price (HUF)
                  <input
                    type="number"
                    min="1"
                    max="1000000000"
                    step="1"
                    required
                    value={input.startingPrice}
                    onChange={(event) => set("startingPrice", Number(event.target.value))}
                  />
                </label>
                <label>
                  Minimum bid increment (HUF)
                  <input
                    type="number"
                    min="1"
                    max="1000000000"
                    step="1"
                    required
                    value={input.bidIncrement}
                    onChange={(event) => set("bidIncrement", Number(event.target.value))}
                  />
                </label>
                <p className="field-help">
                  The first bid must be at least the starting price plus one increment.
                </p>
                <label>
                  Starts at (your local time)
                  <input
                    required
                    type="datetime-local"
                    value={input.startsAt}
                    onChange={(event) => set("startsAt", event.target.value)}
                  />
                </label>
                <label>
                  Ends at (your local time)
                  <input
                    required
                    type="datetime-local"
                    value={input.endsAt}
                    onChange={(event) => set("endsAt", event.target.value)}
                  />
                </label>
                <div className="notice">
                  You can edit or delete your listing before it starts. Once bidding opens, you can
                  only close or cancel it.
                </div>
                <ErrorBox error={error} />
                <button
                  className="button full-width"
                  disabled={busy || aiBusy || uploadComplete}
                  type="submit"
                >
                  {busy ? "Saving your auction..." : editingId ? "Save auction" : "Publish auction"}
                </button>
                {createdId && (
                  <Link className="inline-link" to={`/auctions/${createdId}`}>
                    View saved auction
                  </Link>
                )}
              </section>
            </aside>
          </form>
        )}
      </LoadState>
    </div>
  );
}
